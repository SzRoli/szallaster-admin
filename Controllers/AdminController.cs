using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

[Authorize(Roles = "Admin")]
public partial class AdminController : Controller
{
    private readonly IActivityLogger _log;
    private readonly AppDbContext _db;

    public AdminController(IActivityLogger log, AppDbContext db)
    {
        _log = log;
        _db = db;
    }

    /// <summary>
    /// Jutalék-kimutatás: az Alap csomag jutalékát (3%) Stripe nem tudja automatán
    /// elszámolni, ezért itt, a havi foglalásokból számoljuk ki — a Prémium csomag
    /// jutalékrészét is (a havidíj Stripe-on megy, a jutalék csak itt látszik).
    /// </summary>
    public async Task<IActionResult> Commissions(int? year, int? month)
    {
        var y = year ?? DateTime.Today.Year;
        var m = month ?? DateTime.Today.Month;
        var from = new DateOnly(y, m, 1);
        var to = from.AddMonths(1);

        // MINDEN előfizetés-sor kell (nem csak az épp érvényes), mert a jutalék mértékét a
        // foglalás IDEJÉN élő csomag adja — lásd Services/SubscriptionHistory.
        var allSubs = await _db.Subscriptions.AsNoTracking()
            .Include(s => s.Plan)
            .ToListAsync();
        var subsByPartner = allSubs.GroupBy(s => s.PartnerId).ToDictionary(g => g.Key, g => g.ToList());

        var bookings = await _db.Bookings.AsNoTracking()
            .Where(b => b.Status == BookingStatus.Confirmed && b.StartDate >= from && b.StartDate < to)
            .Select(b => new { b.CreatedAtUtc, b.TotalPrice, PartnerId = b.Workspace!.PartnerId })
            .ToListAsync();
        var bookingsByPartner = bookings.GroupBy(b => b.PartnerId).ToDictionary(g => g.Key, g => g.ToList());

        // Mindenki szerepel a listán, akinek van előfizetés-sora VAGY volt foglalása a hónapban.
        var partnerIds = subsByPartner.Keys.Union(bookingsByPartner.Keys).ToList();
        var partners = await _db.Partners.AsNoTracking()
            .Where(p => partnerIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        var rows = partnerIds.Select(partnerId =>
        {
            var subs = subsByPartner.GetValueOrDefault(partnerId) ?? new List<Subscription>();
            var current = subs
                .Where(s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Paused)
                .OrderByDescending(s => s.CreatedAtUtc)
                .FirstOrDefault();
            partners.TryGetValue(partnerId, out var partner);

            // A hónap foglalásait aszerint bontjuk csoportokra, milyen csomag élt a leadásukkor.
            var slices = (bookingsByPartner.GetValueOrDefault(partnerId) ?? new())
                .Select(b => new { Booking = b, Plan = SubscriptionHistory.PlanAt(subs, b.CreatedAtUtc) })
                .GroupBy(x => new { x.Plan.PlanName, x.Plan.CommissionPercent })
                .Select(g => new AdminCommissionSlice
                {
                    PlanName = g.Key.PlanName,
                    CommissionPercent = g.Key.CommissionPercent,
                    Revenue = g.Sum(x => x.Booking.TotalPrice),
                    Bookings = g.Count()
                })
                .OrderByDescending(slice => slice.Revenue)
                .ToList();

            return new AdminCommissionRow
            {
                PartnerId = partnerId,
                PartnerName = partner is null ? $"#{partnerId}" : (partner.DisplayName ?? partner.Email),
                PlanName = current?.Plan?.Name ?? "—",
                HasActivePlan = current is not null,
                Slices = slices,
                Provider = current?.Provider ?? PaymentProvider.Manual,
                StripeStatus = current?.StripeStatus
            };
        })
        .OrderByDescending(r => r.CommissionAmount)
        .ThenBy(r => r.PartnerName)
        .ToList();

        var vm = new AdminCommissionsVm
        {
            Year = y,
            Month = m,
            Rows = rows,
            QuoteRequests = await _db.QuoteRequests.AsNoTracking()
                .Include(q => q.Partner)
                .OrderByDescending(q => q.CreatedAtUtc)
                .Take(10)
                .ToListAsync()
        };
        return View(vm);
    }

    /// <summary>
    /// Egy partner adott havi foglalásai tételesen, mindegyiknél azzal a csomaggal és jutalék-
    /// százalékkal, ami a foglalás LEADÁSAKOR élt. Ez a lap adja meg a választ arra, hogy egy
    /// konkrét foglalás után 3% vagy 1,5% jár-e.
    /// </summary>
    public async Task<IActionResult> PartnerCommissions(int partnerId, int? year, int? month)
    {
        var y = year ?? DateTime.Today.Year;
        var m = month ?? DateTime.Today.Month;
        var from = new DateOnly(y, m, 1);
        var to = from.AddMonths(1);

        var partner = await _db.Partners.AsNoTracking().FirstOrDefaultAsync(p => p.Id == partnerId);
        if (partner is null) return NotFound();

        var subs = await _db.Subscriptions.AsNoTracking()
            .Include(s => s.Plan)
            .Where(s => s.PartnerId == partnerId)
            .ToListAsync();

        var bookings = await _db.Bookings.AsNoTracking()
            .Where(b => b.Status == BookingStatus.Confirmed && b.StartDate >= from && b.StartDate < to
                        && b.Workspace!.PartnerId == partnerId)
            .OrderBy(b => b.StartDate)
            .Select(b => new
            {
                b.Id,
                b.CreatedAtUtc,
                b.StartDate,
                b.EndDate,
                b.LastName,
                b.FirstName,
                b.TotalPrice,
                ApartmentName = b.Apartment!.Name
            })
            .ToListAsync();

        var vm = new AdminPartnerCommissionsVm
        {
            Year = y,
            Month = m,
            PartnerId = partnerId,
            PartnerName = partner.DisplayName ?? partner.Email,
            History = subs
                .OrderByDescending(s => s.StartedAtUtc)
                .Select(s => new AdminSubscriptionPeriod
                {
                    PlanName = s.Plan?.Name ?? "—",
                    CommissionPercent = s.Plan?.CommissionPercent ?? 0,
                    Cycle = s.Cycle,
                    Provider = s.Provider,
                    Status = s.Status,
                    FromUtc = s.StartedAtUtc,
                    ToUtc = s.CancelledAtUtc
                })
                .ToList(),
            Bookings = bookings.Select(b =>
            {
                var (planName, percent) = SubscriptionHistory.PlanAt(subs, b.CreatedAtUtc);
                return new AdminPartnerBookingRow
                {
                    BookingId = b.Id,
                    Guest = $"{b.LastName} {b.FirstName}".Trim(),
                    ApartmentName = b.ApartmentName,
                    StartDate = b.StartDate,
                    EndDate = b.EndDate,
                    CreatedAtUtc = b.CreatedAtUtc,
                    TotalPrice = b.TotalPrice,
                    PlanName = planName,
                    CommissionPercent = percent
                };
            }).ToList()
        };

        return View(vm);
    }

    // Verziókövető (changelog) – csak admin láthatja.
    public async Task<IActionResult> Changelog()
    {
        await _log.InfoAsync("AdminController.Changelog", "Open", "Verziókövető oldal megnyitva.");

        var releases = ChangeLog.Releases
            .OrderByDescending(r => r.Date)
            .ThenByDescending(r => r.Version, new VersionComparer())
            .ToList();

        ViewData["CurrentVersion"] = ChangeLog.CurrentVersion;
        return View(releases);
    }

    // Egyszerű szemantikus verzió-összehasonlító (pl. 0.10.0 > 0.9.0).
    private sealed class VersionComparer : IComparer<string>
    {
        public int Compare(string? a, string? b)
        {
            int[] pa = Parse(a), pb = Parse(b);
            for (int i = 0; i < 3; i++)
                if (pa[i] != pb[i]) return pa[i].CompareTo(pb[i]);
            return 0;
        }

        private static int[] Parse(string? v)
        {
            var parts = (v ?? "0.0.0").Split('.');
            var r = new int[3];
            for (int i = 0; i < 3 && i < parts.Length; i++) int.TryParse(parts[i], out r[i]);
            return r;
        }
    }
}

public class AdminCommissionsVm
{
    public int Year { get; set; }
    public int Month { get; set; }
    public List<AdminCommissionRow> Rows { get; set; } = new();
    public List<QuoteRequest> QuoteRequests { get; set; } = new();

    public decimal TotalRevenue => Rows.Sum(r => r.Revenue);
    public decimal TotalCommission => Rows.Sum(r => r.CommissionAmount);
    public int ActiveSubscribers => Rows.Count(r => r.HasActivePlan);
}

public class AdminCommissionRow
{
    public int PartnerId { get; set; }
    public string PartnerName { get; set; } = "";

    /// <summary>A partner MAI csomagja — tájékoztatásul. A jutalékot nem ez adja, hanem a
    /// Slices, mert a hónap foglalásai eltérő csomagok alatt keletkezhettek.</summary>
    public string PlanName { get; set; } = "";

    public bool HasActivePlan { get; set; }
    public PaymentProvider Provider { get; set; }
    public string? StripeStatus { get; set; }

    /// <summary>A hónap foglalásai aszerint bontva, milyen csomag élt a leadásuk pillanatában.</summary>
    public List<AdminCommissionSlice> Slices { get; set; } = new();

    public decimal Revenue => Slices.Sum(s => s.Revenue);
    public int Bookings => Slices.Sum(s => s.Bookings);
    public decimal CommissionAmount => Slices.Sum(s => s.CommissionAmount);

    /// <summary>Igaz, ha a hónap foglalásai többféle csomag alá esnek — ilyenkor egyetlen
    /// százalék nem írja le a sort, a bontást kell nézni.</summary>
    public bool IsMixed => Slices.Count > 1;
}

/// <summary>Egy csomag(időszak) alá eső foglalások összesítve, a rá érvényes jutalékkulccsal.</summary>
public class AdminCommissionSlice
{
    public string PlanName { get; set; } = "";
    public decimal CommissionPercent { get; set; }
    public decimal Revenue { get; set; }
    public int Bookings { get; set; }

    public decimal CommissionAmount => Revenue * CommissionPercent / 100m;
}

public class AdminPartnerCommissionsVm
{
    public int Year { get; set; }
    public int Month { get; set; }
    public int PartnerId { get; set; }
    public string PartnerName { get; set; } = "";
    public List<AdminSubscriptionPeriod> History { get; set; } = new();
    public List<AdminPartnerBookingRow> Bookings { get; set; } = new();

    public decimal TotalRevenue => Bookings.Sum(b => b.TotalPrice);
    public decimal TotalCommission => Bookings.Sum(b => b.CommissionAmount);
}

/// <summary>A partner egy előfizetés-időszaka (a váltások miatt több is lehet).</summary>
public class AdminSubscriptionPeriod
{
    public string PlanName { get; set; } = "";
    public decimal CommissionPercent { get; set; }
    public BillingCycle Cycle { get; set; }
    public PaymentProvider Provider { get; set; }
    public SubscriptionStatus Status { get; set; }
    public DateTime FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
}

public class AdminPartnerBookingRow
{
    public int BookingId { get; set; }
    public string Guest { get; set; } = "";
    public string ApartmentName { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public decimal TotalPrice { get; set; }

    /// <summary>A foglalás LEADÁSAKOR érvényes csomag és jutalékkulcs.</summary>
    public string PlanName { get; set; } = "";
    public decimal CommissionPercent { get; set; }

    public decimal CommissionAmount => TotalPrice * CommissionPercent / 100m;
}
