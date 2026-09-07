using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>
/// Takarítás. Két oldala van:
///
/// 1. A PARTNER oldala (/Cleaning): egységenként megmutatja a takarító titkos naptár-linkjét
///    (ezt küldi tovább a takarítójának), és összefoglalja, mikorra esik a takarítás.
/// 2. A TAKARÍTÓ oldala (/takaritas/{token}): bejelentkezés nélkül, csak a takarítási
///    időpontokat mutatja. A védelmet a kitalálhatatlan token adja, és a válasz nem
///    tartalmaz vendégadatot — se nevet, se elérhetőséget, se árat.
/// </summary>
[Authorize]
public class CleaningController : Controller
{
    private readonly AppDbContext _db;
    private readonly CleaningService _cleaning;
    private readonly CurrentWorkspaceService _workspace;
    private readonly IActivityLogger _log;

    public CleaningController(AppDbContext db, CleaningService cleaning,
        CurrentWorkspaceService workspace, IActivityLogger log)
    {
        _db = db;
        _cleaning = cleaning;
        _workspace = workspace;
        _log = log;
    }

    // ---------------- A takarító oldala (bejelentkezés nélkül) ----------------

    /// <summary>
    /// A takarító naptára. Egyetlen foglalható egység takarítási időpontjai havi bontásban.
    /// A tokent a partner adja tovább; aki ismeri, az látja a naptárat — ezért nincs benne
    /// semmilyen vendégadat, és a link bármikor újragenerálható (a régi azonnal elveszti
    /// az érvényét).
    /// </summary>
    [AllowAnonymous]
    public async Task<IActionResult> Board(string token, int? year, int? month)
    {
        if (string.IsNullOrWhiteSpace(token)) return NotFound();

        var apartment = await _db.Apartments.AsNoTracking()
            .Include(a => a.Property)
            .Include(a => a.AvailabilityRule)
            .FirstOrDefaultAsync(a => a.CleanerToken == token);
        if (apartment is null) return NotFound();

        var today = DateOnly.FromDateTime(DateTime.Today);

        var vm = new CleaningBoardVm
        {
            Token = token,
            UnitName = apartment.Name,
            PropertyName = apartment.Property?.Name ?? apartment.Name,
            Address = CleaningService.FormatAddress(apartment),
            CleanerName = apartment.Property?.CleanerName,
            Year = year ?? today.Year,
            Month = month is >= 1 and <= 12 ? month.Value : today.Month
        };

        var monthStart = new DateOnly(vm.Year, vm.Month, 1);
        var monthEnd = monthStart.AddMonths(1);

        // Hétfő-kezdésű rács, a teljes hónapot lefedve — ugyanaz a felosztás, mint a partnernaptárban.
        var gridStart = monthStart.AddDays(-(((int)monthStart.DayOfWeek + 6) % 7));
        var gridEnd = monthEnd.AddDays((8 - (int)monthEnd.DayOfWeek) % 7);

        var tasks = await _cleaning.TasksAsync(apartment, gridStart, gridEnd);

        for (var d = gridStart; d < gridEnd; d = d.AddDays(1))
        {
            vm.Days.Add(new CleaningBoardVm.DayCell
            {
                Date = d,
                InMonth = d >= monthStart && d < monthEnd,
                IsWeekend = d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday,
                Tasks = tasks.Where(t => t.Date == d).ToList()
            });
        }

        vm.Tasks = tasks.Where(t => t.Date >= monthStart && t.Date < monthEnd).ToList();

        // A telefonon megnyitott linknél ez a lényeg: mi jön legközelebb. A hónaptól
        // függetlenül a MAI naptól előre nézünk két hetet.
        vm.Upcoming = (await _cleaning.TasksAsync(apartment, today, today.AddDays(14)))
            .Where(t => t.End >= DateTime.Now)
            .Take(5)
            .ToList();

        Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
        return View(vm);
    }

    // ---------------- A partner oldala ----------------

    /// <summary>Egységenként a takarítási beállítások és a továbbküldhető takarító-link.</summary>
    public async Task<IActionResult> Index()
    {
        var workspaceId = await _workspace.GetIdAsync();

        var apartments = await _db.Apartments
            .Where(a => a.WorkspaceId == workspaceId)
            .Include(a => a.Property)
            .Include(a => a.AvailabilityRule)
            .OrderBy(a => a.Property!.Name).ThenBy(a => a.Name)
            .ToListAsync();

        // A link magától létrejön — a partnernek semmit nem kell "engedélyeznie" hozzá.
        await _cleaning.EnsureTokensAsync(apartments);

        // A "következő takarítás" oszlophoz EGY lekérdezés fut az összes egységre —
        // egységenként külön kérdezni a foglalásokat feleslegesen sok kört jelentene.
        var today = DateOnly.FromDateTime(DateTime.Today);
        var horizon = today.AddDays(60);
        var upcoming = (await _db.Bookings.AsNoTracking()
                .Where(b => b.WorkspaceId == workspaceId
                            && b.Status == BookingStatus.Confirmed
                            && b.EndDate >= today.AddDays(-1)
                            && b.StartDate <= horizon)
                .OrderBy(b => b.StartDate)
                .ToListAsync())
            .GroupBy(b => b.ApartmentId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var vm = new CleaningPageVm();
        foreach (var apartment in apartments)
        {
            var property = apartment.Property;
            vm.Units.Add(new CleaningUnitVm
            {
                ApartmentId = apartment.Id,
                UnitName = apartment.Name,
                PropertyName = apartment.Property?.Name ?? "Önálló egység",
                IsActive = apartment.IsActive,
                BoardUrl = _cleaning.BoardUrl(apartment.CleanerToken, Request),
                PropertyId = property?.Id,
                CleaningMinutes = BookingEngine.EffectiveCleaningMinutes(apartment),
                Timing = BookingEngine.EffectiveCleaningTiming(apartment),
                OffsetMinutes = BookingEngine.EffectiveCleaningOffset(apartment),
                NotifyMinutesBefore = property?.CleanerNotifyMinutesBefore ?? 0,
                CleanerName = property?.CleanerName,
                CleanerEmail = property?.CleanerEmail,
                CleanerPhone = property?.CleanerPhone,
                NextTask = NextTask(apartment, upcoming.GetValueOrDefault(apartment.Id))
            });
        }

        return View(vm);
    }

    /// <summary>Új token az egységhez — a korábban kiadott link ettől azonnal érvénytelen.
    /// Akkor kell, ha a takarító elhagyta a céget, vagy a link rossz kézbe került.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegenerateToken(int apartmentId)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var apartment = await _db.Apartments
            .FirstOrDefaultAsync(a => a.Id == apartmentId && a.WorkspaceId == workspaceId);
        if (apartment is null) return NotFound();

        apartment.CleanerToken = CleaningService.NewToken();
        await _db.SaveChangesAsync();

        await _log.InfoAsync("CleaningController.RegenerateToken", "Update",
            $"Takarító-link újragenerálva: egység #{apartmentId}.");

        TempData["Message"] = $"Új link készült a(z) {apartment.Name} egységhez — a korábbi link már nem működik. Küldd el az újat a takarítódnak.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>A legközelebbi takarítás — a partner ebből látja, hogy a beállítás tényleg él.</summary>
    private static CleaningTask? NextTask(Apartment apartment, List<Booking>? bookings)
    {
        if (bookings is null || bookings.Count == 0) return null;

        return CleaningService.BuildTasks(apartment, bookings)
            .Where(t => t.End >= DateTime.Now)
            .OrderBy(t => t.Start)
            .FirstOrDefault();
    }
}
