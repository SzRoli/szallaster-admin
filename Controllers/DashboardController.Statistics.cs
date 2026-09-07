using System.Text;
using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>
/// A vezérlőpult statisztika-blokkja: a partner saját foglalási/bevételi számai, rögtön
/// belépés után. (Korábban külön /Statistics oldal volt — az egész ide olvadt be.)
/// </summary>
public partial class DashboardController
{
    /// <summary>Foglalás-lista a vezérlőpulton: ennél többet nem mutatunk, a teljes halmaz
    /// a CSV-exportban érhető el.</summary>
    private const int BookingRowLimit = 25;

    /// <summary>A választott időszak kezdő/záró (záró: exkluzív) napja és a felirata.</summary>
    private async Task<(DateOnly From, DateOnly To, string Label)> ResolveRangeAsync(int workspaceId, string range)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var to = today.AddDays(1);

        switch (range)
        {
            case "quarter":
                return (today.AddMonths(-3).AddDays(1), to, "utolsó 3 hónap");
            case "year":
                return (today.AddYears(-1).AddDays(1), to, "elmúlt 12 hónap");
            case "all":
                // Az első foglalástól — ha még egy sincs, essünk vissza az utolsó 30 napra,
                // hogy a nulla hosszú tartomány ne osszon nullával.
                var first = await _db.Bookings.AsNoTracking()
                    .Where(b => b.WorkspaceId == workspaceId)
                    .OrderBy(b => b.StartDate)
                    .Select(b => (DateOnly?)b.StartDate)
                    .FirstOrDefaultAsync();
                return (first ?? today.AddDays(-29), to, "összesen, indulás óta");
            default:
                return (today.AddDays(-29), to, "utolsó 30 nap");
        }
    }

    private async Task<DashboardStatsVm> BuildStatsAsync(int workspaceId, string range)
    {
        range = range switch { "quarter" or "year" or "all" => range, _ => "month" };
        var (from, to, rangeLabel) = await ResolveRangeAsync(workspaceId, range);

        var days = Math.Max(1, to.DayNumber - from.DayNumber);
        var prevFrom = from.AddDays(-days);

        var vm = new DashboardStatsVm
        {
            Range = range,
            RangeLabel = rangeLabel,
            From = from,
            To = to.AddDays(-1)
        };

        // Egy lekérdezés az előző + a jelenlegi időszakra — a kettéválasztás memóriában
        // történik, így a százalékos változáshoz nem kell külön körbefordulni az adatbázishoz.
        var rows = await _db.Bookings.AsNoTracking()
            .Where(b => b.WorkspaceId == workspaceId && b.StartDate >= prevFrom && b.StartDate < to)
            .Select(b => new BookingStatRow
            {
                Id = b.Id,
                StartDate = b.StartDate,
                EndDate = b.EndDate,
                Units = b.Units,
                TotalPrice = b.TotalPrice,
                CreatedAtUtc = b.CreatedAtUtc,
                Status = b.Status,
                Email = b.Email,
                GuestName = b.LastName + " " + b.FirstName,
                ApartmentId = b.ApartmentId,
                ApartmentName = b.Apartment!.Name,
                PropertyId = b.Apartment.PropertyId,
                PropertyName = b.Apartment.Property != null ? b.Apartment.Property.Name : b.Apartment.Name,
                Currency = b.Apartment.Property != null ? b.Apartment.Property.Currency : Currency.HUF
            })
            .ToListAsync();

        var current = rows.Where(b => b.StartDate >= from).ToList();
        var previous = rows.Where(b => b.StartDate < from).ToList();
        var confirmed = current.Where(b => b.Status == BookingStatus.Confirmed).ToList();
        var confirmedPrev = previous.Where(b => b.Status == BookingStatus.Confirmed).ToList();

        // ---- Bevétel (pénznemenként, mert egy munkaterületen lehet Ft-os és eurós szállás is) ----
        vm.RevenueByCurrency = confirmed.GroupBy(b => b.Currency)
            .Select(g => (g.Key, g.Sum(b => b.TotalPrice)))
            .OrderByDescending(x => x.Item2)
            .ToList();
        vm.PrimaryCurrency = vm.RevenueByCurrency.Count > 0 ? vm.RevenueByCurrency[0].Currency : Currency.HUF;

        var revenueNow = confirmed.Where(b => b.Currency == vm.PrimaryCurrency).Sum(b => b.TotalPrice);
        var revenuePrev = confirmedPrev.Where(b => b.Currency == vm.PrimaryCurrency).Sum(b => b.TotalPrice);
        vm.RevenueDeltaPct = Delta((double)revenuePrev, (double)revenueNow);

        // ---- Foglalásszám ----
        vm.BookingCount = confirmed.Count;
        vm.BookingDeltaPct = Delta(confirmedPrev.Count, confirmed.Count);

        // ---- Kihasználtság: lefoglalt egység-éjszaka / kiadható egység-éjszaka ----
        var unitCount = await _db.Apartments.AsNoTracking()
            .Where(a => a.WorkspaceId == workspaceId && a.IsActive)
            .SumAsync(a => (int?)a.UnitCount) ?? 0;
        vm.UnitCount = unitCount;
        vm.OccupancyPct = Occupancy(confirmed, from, to, unitCount);
        // Ha az előző időszakban egy foglalás sem volt (pl. az „Összesen” nézetnél a kezdés
        // előtti üres időszak), a különbség csak a mostani értéket ismételné — inkább nem mutatjuk.
        var occupancyPrev = Occupancy(confirmedPrev, prevFrom, from, unitCount);
        vm.OccupancyDeltaPoints = confirmedPrev.Count == 0 ? null : vm.OccupancyPct - occupancyPrev;

        // ---- Értékelések (1–10 skálán, szempontok átlagaként) ----
        var reviews = await _db.Reviews.AsNoTracking()
            .Where(r => r.WorkspaceId == workspaceId)
            .Select(r => new
            {
                r.CreatedAtUtc,
                r.PropertyId,
                r.ApartmentId,
                Avg = r.Scores.Any() ? r.Scores.Average(s => (double)s.Score) : (double?)null
            })
            .ToListAsync();

        var fromUtc = from.ToDateTime(TimeOnly.MinValue);
        var toUtc = to.ToDateTime(TimeOnly.MinValue);
        var prevFromUtc = prevFrom.ToDateTime(TimeOnly.MinValue);

        var reviewsNow = reviews.Where(r => r.CreatedAtUtc >= fromUtc && r.CreatedAtUtc < toUtc).ToList();
        var reviewsPrev = reviews.Where(r => r.CreatedAtUtc >= prevFromUtc && r.CreatedAtUtc < fromUtc).ToList();
        vm.ReviewCount = reviewsNow.Count;
        vm.ReviewDeltaPct = Delta(reviewsPrev.Count, reviewsNow.Count);
        // Az átlagos értékelés mindig a teljes előzményből számol — egy időszakon belüli
        // néhány vélemény átlaga félrevezetően ugrálna.
        var scored = reviews.Where(r => r.Avg.HasValue).Select(r => r.Avg!.Value).ToList();
        vm.AvgRating = scored.Count == 0 ? null : scored.Average();
        vm.TotalReviewCount = reviews.Count;

        // ---- Bevétel-trend: az időszak hosszához illő bontásban, hézagok nélkül ----
        BuildTrend(vm, confirmed, from, to, range);

        // ---- Top szálláshelyek bevétel szerint ----
        var ratingByKey = reviews
            .Where(r => r.Avg.HasValue)
            .GroupBy(r => r.PropertyId ?? (r.ApartmentId.HasValue ? -r.ApartmentId.Value : 0))
            .ToDictionary(g => g.Key, g => g.Average(r => r.Avg!.Value));

        var byProperty = confirmed
            .GroupBy(b => b.PropertyId ?? -b.ApartmentId)
            .Select(g => new DashboardTopStayRow
            {
                Key = g.Key,
                Name = g.First().PropertyName,
                Bookings = g.Count(),
                Currency = g.First().Currency,
                Revenue = g.Sum(b => b.TotalPrice),
                Rating = ratingByKey.TryGetValue(g.Key, out var rating) ? rating : null
            })
            .OrderByDescending(r => r.Revenue)
            .ToList();

        // A sávok a legnagyobb bevételű szálláshelyhez arányosítva (nem a teljes bevételhez) —
        // így két szálláshelynél is látszik a különbség, nem lesz mindkettő félig tele.
        var maxRevenue = byProperty.Count == 0 ? 0m : byProperty.Max(r => r.Revenue);
        foreach (var r in byProperty)
            r.Pct = maxRevenue <= 0 ? 0 : (double)(r.Revenue / maxRevenue) * 100;
        vm.TopStays = byProperty;

        // ---- Foglalás-táblázat (minden státusz, a legfrissebb érkezések elöl) ----
        vm.BookingRowsTotal = current.Count;
        vm.BookingRows = current
            .OrderByDescending(b => b.StartDate)
            .Take(BookingRowLimit)
            .Select(ToRow)
            .ToList();

        // ---- További mutatók (a korábbi külön Statisztika oldalról) ----
        vm.AvgStayNights = confirmed.Count == 0 ? 0 : confirmed.Average(b => b.EndDate.DayNumber - b.StartDate.DayNumber);
        vm.AvgLeadDays = confirmed.Count == 0
            ? 0
            : confirmed.Average(b => (b.StartDate.ToDateTime(TimeOnly.MinValue) - b.CreatedAtUtc).TotalDays);
        vm.CancellationRate = current.Count == 0
            ? 0
            : current.Count(b => b.Status is BookingStatus.Cancelled or BookingStatus.Rejected) / (double)current.Count;
        var distinctEmails = confirmed.Select(b => b.Email.ToLowerInvariant()).Distinct().Count();
        vm.RepeatGuestRate = confirmed.Count == 0 ? 0 : Math.Max(0, confirmed.Count - distinctEmails) / (double)confirmed.Count;

        await BuildHeatmapAsync(vm, workspaceId, unitCount);
        return vm;
    }

    /// <summary>A foglalás-lista letöltése Excelbe (pontosvesszős CSV, BOM-mal — így a magyar
    /// Excel ékezethelyesen és oszlopokra bontva nyitja meg).</summary>
    public async Task<IActionResult> ExportBookings(string range = "month")
    {
        var workspaceId = await _workspace.GetIdAsync();
        range = range switch { "quarter" or "year" or "all" => range, _ => "month" };
        var (from, to, _) = await ResolveRangeAsync(workspaceId, range);

        var rows = await _db.Bookings.AsNoTracking()
            .Where(b => b.WorkspaceId == workspaceId && b.StartDate >= from && b.StartDate < to)
            .OrderByDescending(b => b.StartDate)
            .Select(b => new BookingStatRow
            {
                Id = b.Id,
                StartDate = b.StartDate,
                EndDate = b.EndDate,
                Units = b.Units,
                TotalPrice = b.TotalPrice,
                CreatedAtUtc = b.CreatedAtUtc,
                Status = b.Status,
                Email = b.Email,
                GuestName = b.LastName + " " + b.FirstName,
                ApartmentId = b.ApartmentId,
                ApartmentName = b.Apartment!.Name,
                PropertyId = b.Apartment.PropertyId,
                PropertyName = b.Apartment.Property != null ? b.Apartment.Property.Name : b.Apartment.Name,
                Currency = b.Apartment.Property != null ? b.Apartment.Property.Currency : Currency.HUF
            })
            .ToListAsync();

        var csv = new StringBuilder();
        csv.AppendLine("Vendég;Szálláshely;Egység;Bejelentkezés;Kijelentkezés;Éjszakák;Összeg;Pénznem;Státusz");
        foreach (var b in rows)
        {
            csv.Append(Csv(b.GuestName)).Append(';')
                .Append(Csv(b.PropertyName)).Append(';')
                .Append(Csv(b.ApartmentName)).Append(';')
                .Append(b.StartDate.ToString("yyyy.MM.dd.")).Append(';')
                .Append(b.EndDate.ToString("yyyy.MM.dd.")).Append(';')
                .Append(b.EndDate.DayNumber - b.StartDate.DayNumber).Append(';')
                .Append(Math.Round(b.TotalPrice).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(';')
                .Append(b.Currency).Append(';')
                .Append(Csv(Labels.Of(b.Status)))
                .AppendLine();
        }

        await _log.InfoAsync("DashboardController.ExportBookings", "Export", $"Foglalás-export ({range}, {rows.Count} sor).");

        var bytes = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        return File(bytes, "text/csv", $"foglalasok_{range}.csv");
    }

    // ---------- Segéd ----------

    private static string Csv(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";

    /// <summary>Százalékos változás az előző időszakhoz képest. Nulla bázisnál nincs értelmes
    /// százalék (nullról indulva minden „végtelen” növekedés), ilyenkor null.</summary>
    private static double? Delta(double previous, double now)
        => previous <= 0 ? null : (now - previous) / previous * 100;

    /// <summary>Kihasználtság: a tartományba eső lefoglalt egység-éjszakák aránya az összes
    /// kiadható egység-éjszakához. A tartomány szélén lógó foglalások levágva számítanak.</summary>
    private static double Occupancy(List<BookingStatRow> bookings, DateOnly from, DateOnly to, int unitCount)
    {
        var capacity = (long)unitCount * Math.Max(1, to.DayNumber - from.DayNumber);
        if (capacity <= 0) return 0;

        long booked = 0;
        foreach (var b in bookings)
        {
            var start = b.StartDate < from ? from : b.StartDate;
            var end = b.EndDate > to ? to : b.EndDate;
            var nights = end.DayNumber - start.DayNumber;
            if (nights > 0) booked += (long)nights * Math.Max(1, b.Units);
        }
        return Math.Min(100, booked / (double)capacity * 100);
    }

    /// <summary>Bevétel-trend hézagmentesen: az üres időszakok is bekerülnek nullával,
    /// különben a görbe hamis, folytonos emelkedést mutatna.</summary>
    private static void BuildTrend(DashboardStatsVm vm, List<BookingStatRow> confirmed, DateOnly from, DateOnly to, string range)
    {
        var hu = System.Globalization.CultureInfo.GetCultureInfo("hu-HU");
        var currency = vm.PrimaryCurrency;
        var inCurrency = confirmed.Where(b => b.Currency == currency).ToList();

        var buckets = new List<(DateOnly Key, string Label)>();
        switch (range)
        {
            case "quarter":
                var weekStart = from.AddDays(-(((int)from.DayOfWeek + 6) % 7));
                for (var d = weekStart; d < to; d = d.AddDays(7))
                    buckets.Add((d, d.ToString("MM.dd.")));
                break;
            case "year":
                var monthStart = new DateOnly(from.Year, from.Month, 1);
                for (var d = monthStart; d < to; d = d.AddMonths(1))
                    buckets.Add((d, d.ToDateTime(TimeOnly.MinValue).ToString("MMM", hu)));
                break;
            case "all":
                for (var y = from.Year; y <= to.AddDays(-1).Year; y++)
                    buckets.Add((new DateOnly(y, 1, 1), y.ToString()));
                break;
            default:
                for (var d = from; d < to; d = d.AddDays(1))
                    buckets.Add((d, d.ToString("MM.dd.")));
                break;
        }

        DateOnly KeyOf(DateOnly date) => range switch
        {
            "quarter" => date.AddDays(-(((int)date.DayOfWeek + 6) % 7)),
            "year" => new DateOnly(date.Year, date.Month, 1),
            "all" => new DateOnly(date.Year, 1, 1),
            _ => date
        };

        var revenue = inCurrency.GroupBy(b => KeyOf(b.StartDate)).ToDictionary(g => g.Key, g => g.Sum(b => b.TotalPrice));
        var counts = confirmed.GroupBy(b => KeyOf(b.StartDate)).ToDictionary(g => g.Key, g => g.Count());

        foreach (var (key, label) in buckets)
        {
            vm.TrendLabels.Add(label);
            vm.TrendKeys.Add(key);
            vm.TrendRevenue.Add(revenue.GetValueOrDefault(key));
            vm.TrendBookings.Add(counts.GetValueOrDefault(key));
        }
    }

    /// <summary>Foglaltsági naptár az elmúlt 12 hónapra, hónapokra bontva — a felső
    /// időszak-választótól függetlenül mindig ugyanazt az ablakot mutatja. A rácsot
    /// hónaponként külön kis naptárként rajzoljuk ki, így látszik, hogy napokról van szó.</summary>
    private async Task BuildHeatmapAsync(DashboardStatsVm vm, int workspaceId, int unitCount)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        var firstMonth = thisMonth.AddMonths(-11);
        // A futó hónapot végig kirajzoljuk: a jövőbeli napokon már lehet foglalás, azt
        // érdemes látni — csak halványabb stílust kapnak a nézetben.
        var heatmapTo = thisMonth.AddMonths(1);

        var bookings = await _db.Bookings.AsNoTracking()
            .Where(b => b.WorkspaceId == workspaceId && b.Status == BookingStatus.Confirmed
                        && b.EndDate > firstMonth && b.StartDate < heatmapTo)
            .Select(b => new { b.StartDate, b.EndDate, b.Units })
            .ToListAsync();

        var dayCounts = new Dictionary<DateOnly, int>();
        foreach (var b in bookings)
        {
            var d = b.StartDate < firstMonth ? firstMonth : b.StartDate;
            var end = b.EndDate > heatmapTo ? heatmapTo : b.EndDate;
            for (; d < end; d = d.AddDays(1))
                dayCounts[d] = dayCounts.GetValueOrDefault(d) + Math.Max(b.Units, 1);
        }

        var hu = System.Globalization.CultureInfo.GetCultureInfo("hu-HU");
        for (var m = firstMonth; m <= thisMonth; m = m.AddMonths(1))
        {
            var start = m.ToDateTime(TimeOnly.MinValue);
            var month = new DashboardHeatmapMonth
            {
                Month = m,
                // Az évszám csak januárnál és a legelső hónapnál kell — különben zaj.
                Label = m == firstMonth || m.Month == 1 ? start.ToString("yyyy. MMM", hu) : start.ToString("MMM", hu),
                LeadingBlanks = ((int)m.DayOfWeek + 6) % 7
            };

            var daysInMonth = DateTime.DaysInMonth(m.Year, m.Month);
            for (var d = m; d < m.AddMonths(1); d = d.AddDays(1))
            {
                var count = dayCounts.GetValueOrDefault(d);
                if (count > 0)
                {
                    month.BookedDays++;
                    month.UnitNights += count;
                }
                month.Days.Add(new DashboardHeatmapCell
                {
                    Date = d,
                    Count = count,
                    IsFuture = d > today,
                    IsToday = d == today
                });
            }

            var capacity = (long)unitCount * daysInMonth;
            month.OccupancyPct = capacity <= 0 ? 0 : Math.Min(100, month.UnitNights / (double)capacity * 100);
            vm.HeatmapMonths.Add(month);
        }

        vm.HeatmapMax = dayCounts.Values.DefaultIfEmpty(1).Max();
    }

    private static DashboardBookingRow ToRow(BookingStatRow b) => new()
    {
        Id = b.Id,
        Guest = b.GuestName.Trim(),
        Stay = b.PropertyName,
        Unit = b.ApartmentName,
        CheckIn = b.StartDate,
        CheckOut = b.EndDate,
        Nights = b.EndDate.DayNumber - b.StartDate.DayNumber,
        Amount = b.TotalPrice,
        Currency = b.Currency,
        Status = b.Status
    };

    /// <summary>Az adatbázisból behúzott nyers foglalás-sor (csak a statisztikához kellő mezők).</summary>
    private class BookingStatRow
    {
        public int Id { get; init; }
        public DateOnly StartDate { get; init; }
        public DateOnly EndDate { get; init; }
        public int Units { get; init; }
        public decimal TotalPrice { get; init; }
        public DateTime CreatedAtUtc { get; init; }
        public BookingStatus Status { get; init; }
        public string Email { get; init; } = "";
        public string GuestName { get; init; } = "";
        public int ApartmentId { get; init; }
        public string ApartmentName { get; init; } = "";
        public int? PropertyId { get; init; }
        public string PropertyName { get; init; } = "";
        public Currency Currency { get; init; }
    }
}
