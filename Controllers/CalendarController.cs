using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>
/// Naptár törzs: apartmanonkénti havi foglaltsági nézet, foglalások
/// jóváhagyása/elutasítása, kézi zárolások kezelése.
/// </summary>
[Authorize]
public class CalendarController : Controller
{
    private readonly AppDbContext _db;
    private readonly IActivityLogger _log;
    private readonly BookingMailer _mailer;
    private readonly BookingEngine _engine;
    private readonly CurrentWorkspaceService _workspace;

    public CalendarController(AppDbContext db, IActivityLogger log, BookingMailer mailer, BookingEngine engine, CurrentWorkspaceService workspace)
    {
        _db = db;
        _log = log;
        _mailer = mailer;
        _engine = engine;
        _workspace = workspace;
    }

    public async Task<IActionResult> Index(int? apartmentId, int? year, int? month)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);

        var vm = new CalendarVm
        {
            Year = year ?? today.Year,
            Month = month is >= 1 and <= 12 ? month.Value : today.Month,
            Apartments = await _db.Apartments
                .Where(a => a.WorkspaceId == workspaceId)
                .OrderBy(a => a.Name)
                .ToListAsync()
        };

        vm.PendingBookings = await _db.Bookings
            .Where(b => b.WorkspaceId == workspaceId && b.Status == BookingStatus.Pending)
            .Include(b => b.Apartment).ThenInclude(a => a!.Property)
            .OrderBy(b => b.StartDate)
            .ToListAsync();

        vm.Selected = vm.Apartments.FirstOrDefault(a => a.Id == apartmentId) ?? vm.Apartments.FirstOrDefault();
        if (vm.Selected is null) return View(vm);

        // A szabály kell a "kiadható-e" jelöléshez, az árszabályok a napi árakhoz
        // (az új időszakos árszabályok a szálláshelyen élnek).
        await _db.Entry(vm.Selected).Reference(a => a.AvailabilityRule).LoadAsync();
        await _db.Entry(vm.Selected).Reference(a => a.PriceRule).Query().Include(r => r.Items).LoadAsync();
        await _db.Entry(vm.Selected).Reference(a => a.Property).Query().Include(p => p.RatePlans).LoadAsync();
        await _db.Entry(vm.Selected).Collection(a => a.Offers).Query()
            .Include(o => o.Rates).LoadAsync();

        var monthStart = new DateOnly(vm.Year, vm.Month, 1);
        var monthEnd = monthStart.AddMonths(1);

        // Hétfő-kezdésű rács, a teljes hónapot lefedve.
        var gridStart = monthStart.AddDays(-(((int)monthStart.DayOfWeek + 6) % 7));
        var gridEnd = monthEnd.AddDays((8 - (int)monthEnd.DayOfWeek) % 7);

        vm.MonthBookings = await _db.Bookings
            .Where(b => b.ApartmentId == vm.Selected.Id
                        && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed)
                        && b.StartDate < gridEnd && gridStart < b.EndDate)
            .OrderBy(b => b.StartDate)
            .ToListAsync();

        vm.MonthBlocks = await _db.CalendarBlocks
            .Where(x => x.ApartmentId == vm.Selected.Id && x.StartDate < gridEnd && gridStart < x.EndDate)
            .OrderBy(x => x.StartDate)
            .ToListAsync();

        var dayPrices = await _engine.DayPricesAsync(vm.Selected.Id, gridStart, gridEnd);

        // A takarítási sávokat ugyanaz a logika adja, mint a takarító naptárának — így a
        // partner pontosan azt látja a naptárában, ami a takarítójánál is megjelenik.
        var cleanings = CleaningService.BuildTasks(vm.Selected,
            vm.MonthBookings.Where(b => b.Status == BookingStatus.Confirmed));

        for (var d = gridStart; d < gridEnd; d = d.AddDays(1))
        {
            var cell = new CalendarVm.DayCell
            {
                Date = d,
                InMonth = d >= monthStart && d < monthEnd,
                IsWeekend = d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday,
                IsHoliday = HungarianHolidays.IsHoliday(d),
                Open = BookingEngine.NightOpen(vm.Selected.AvailabilityRule, d),
                Booking = vm.MonthBookings.FirstOrDefault(b => b.StartDate <= d && d < b.EndDate),
                Block = vm.MonthBlocks.FirstOrDefault(x => x.StartDate <= d && d < x.EndDate),
                Cleanings = cleanings.Where(t => t.Date == d).OrderBy(t => t.Start).ToList(),
                    Price = vm.Selected.Offers.Any()
                        ? vm.Selected.Offers.Select(o => o.Rates.Any()
                            ? BookingEngine.OfferNightPrice(o.Rates, d)
                            : BookingEngine.UnitNightPrice(vm.Selected, d, dayPrices))
                        .Where(p => p.HasValue).Select(p => p!.Value).Cast<decimal?>().Min()
                    : BookingEngine.UnitNightPrice(vm.Selected, d, dayPrices),
                PricePerPerson = !vm.Selected.Offers.Any() || vm.Selected.Offers.All(o => o.PriceMode == PriceMode.PerPerson),
                HasOverride = dayPrices.ContainsKey(d)
            };
            vm.Days.Add(cell);
        }

        return View(vm);
    }

    // ---------- Napi egyedi ár ----------

    /// <summary>Egyedi ár beállítása egyetlen napra (felülírja a szabály szerinti árat).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDayPrice(int apartmentId, DateOnly date, decimal price, string? returnUrl)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var apartment = await _db.Apartments.Include(a => a.Property)
            .FirstOrDefaultAsync(a => a.Id == apartmentId && a.WorkspaceId == workspaceId);
        if (apartment is null) return NotFound();
        var currency = apartment.Property?.Currency ?? Currency.HUF;

        if (price <= 0)
        {
            TempData["Error"] = "Az ár csak pozitív szám lehet.";
        }
        else
        {
            var existing = await _db.DayPrices.FirstOrDefaultAsync(p => p.ApartmentId == apartmentId && p.Date == date);
            if (existing is null)
                _db.DayPrices.Add(new DayPrice { WorkspaceId = workspaceId, ApartmentId = apartmentId, Date = date, Price = price });
            else
                existing.Price = price;

            await _db.SaveChangesAsync();
            await _log.InfoAsync("CalendarController.SetDayPrice", "Update",
                $"Napi egyedi ár: apartman #{apartmentId}, {date} → {Labels.FormatMoney(price, currency)}.");
            TempData["Message"] = $"Egyedi ár beállítva: {date:yyyy.MM.dd.} → {Labels.FormatMoney(price, currency)}.";
        }

        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!);
    }

    /// <summary>A napi egyedi ár törlése — a nap visszaáll a szabály szerinti árra.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClearDayPrice(int apartmentId, DateOnly date, string? returnUrl)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var row = await _db.DayPrices.FirstOrDefaultAsync(p =>
            p.ApartmentId == apartmentId && p.Date == date && p.WorkspaceId == workspaceId);
        if (row is not null)
        {
            _db.DayPrices.Remove(row);
            await _db.SaveChangesAsync();
            await _log.InfoAsync("CalendarController.ClearDayPrice", "Delete",
                $"Napi egyedi ár törölve: apartman #{apartmentId}, {date}.");
            TempData["Message"] = $"Egyedi ár törölve — {date:yyyy.MM.dd.} újra a szabály szerinti áron megy.";
        }

        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!);
    }

    // ---------- Egy napos zárolás / feloldás ----------

    /// <summary>Egyetlen nap kézi zárolása a naptárból.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BlockDay(int apartmentId, DateOnly date, string? note, string? returnUrl)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var apartment = await _db.Apartments.FirstOrDefaultAsync(a => a.Id == apartmentId && a.WorkspaceId == workspaceId);
        if (apartment is null) return NotFound();

        var already = await _db.CalendarBlocks.AnyAsync(x =>
            x.ApartmentId == apartmentId && x.StartDate <= date && date < x.EndDate);
        if (!already)
        {
            _db.CalendarBlocks.Add(new CalendarBlock
            {
                WorkspaceId = workspaceId,
                ApartmentId = apartmentId,
                StartDate = date,
                EndDate = date.AddDays(1),
                Note = note?.Trim()
            });
            await _db.SaveChangesAsync();
            await _log.InfoAsync("CalendarController.BlockDay", "Create", $"Nap zárolva: apartman #{apartmentId}, {date}.");
        }

        TempData["Message"] = $"{date:yyyy.MM.dd.} zárolva — nem foglalható.";
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!);
    }

    /// <summary>
    /// Egyetlen nap feloldása. Ha a nap egy hosszabb zárolás közepére esik,
    /// a zárolást kettévágjuk, a széleknél pedig megrövidítjük.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UnblockDay(int apartmentId, DateOnly date, string? returnUrl)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var block = await _db.CalendarBlocks.FirstOrDefaultAsync(x =>
            x.ApartmentId == apartmentId && x.WorkspaceId == workspaceId
            && x.StartDate <= date && date < x.EndDate);

        // A külső naptárból (iCal) érkezett zárolást itt nem engedjük feloldani: a következő
        // szinkron úgyis visszahozná, amíg a foglalás a csatornán él. Ott kell lemondani.
        if (block is not null && block.IsExternal)
        {
            TempData["Error"] = "Ez a zárolás egy külső naptárból érkezett — a csatornánál kell lemondani a foglalást.";
            return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!);
        }

        if (block is not null)
        {
            var singleDay = block.StartDate == date && block.EndDate == date.AddDays(1);
            if (singleDay)
            {
                _db.CalendarBlocks.Remove(block);
            }
            else if (block.StartDate == date)
            {
                block.StartDate = date.AddDays(1);
            }
            else if (block.EndDate == date.AddDays(1))
            {
                block.EndDate = date;
            }
            else
            {
                // A nap a zárolás közepén van → kettévágás.
                _db.CalendarBlocks.Add(new CalendarBlock
                {
                    WorkspaceId = workspaceId,
                    ApartmentId = apartmentId,
                    StartDate = date.AddDays(1),
                    EndDate = block.EndDate,
                    Note = block.Note
                });
                block.EndDate = date;
            }

            await _db.SaveChangesAsync();
            await _log.InfoAsync("CalendarController.UnblockDay", "Delete", $"Nap feloldva: apartman #{apartmentId}, {date}.");
            TempData["Message"] = $"{date:yyyy.MM.dd.} feloldva — újra foglalható.";
        }

        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? returnUrl)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var booking = await _db.Bookings
            .Where(b => b.Id == id && b.WorkspaceId == workspaceId && b.Status == BookingStatus.Pending)
            .Include(b => b.Apartment)!.ThenInclude(a => a!.AvailabilityRule)
            .Include(b => b.Workspace)
            .FirstOrDefaultAsync();
        if (booking is null) return NotFound();

        booking.Status = BookingStatus.Confirmed;
        booking.DecidedAtUtc = DateTime.UtcNow;
        // Takarítási pillanatkép: a jóváhagyás pillanatában érvényes hossz, időzítés és eltolás.
        // A szabály későbbi módosítása így nem írja át a már legenerált (és a takarítónak
        // esetleg már kiküldött) időpontokat.
        booking.CleaningMinutes = BookingEngine.EffectiveCleaningMinutes(booking.Apartment!);
        booking.CleaningTiming = BookingEngine.EffectiveCleaningTiming(booking.Apartment!);
        booking.CleaningOffsetMinutes = BookingEngine.EffectiveCleaningOffset(booking.Apartment!);
        await _db.SaveChangesAsync();

        await _mailer.SendAsync(booking, EmailTemplateType.BookingConfirmed);
        await _log.InfoAsync("CalendarController.Approve", "Confirm",
            $"Foglalás jóváhagyva: #{booking.Id} ({booking.LastName} {booking.FirstName}, {booking.StartDate}–{booking.EndDate}).");

        TempData["Message"] = "Foglalás jóváhagyva, a vendég emailben értesült. A takarítási blokk bekerült a naptárba.";
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string reason, string? returnUrl)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var booking = await _db.Bookings
            .Where(b => b.Id == id && b.WorkspaceId == workspaceId && b.Status == BookingStatus.Pending)
            .Include(b => b.Apartment)
            .Include(b => b.Workspace)
            .FirstOrDefaultAsync();
        if (booking is null) return NotFound();

        booking.Status = BookingStatus.Rejected;
        booking.RejectReason = string.IsNullOrWhiteSpace(reason) ? "A szállásadó nem adott meg indoklást." : reason.Trim();
        booking.DecidedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _mailer.SendAsync(booking, EmailTemplateType.BookingRejected);
        await _log.InfoAsync("CalendarController.Reject", "Reject",
            $"Foglalás elutasítva: #{booking.Id}, indok: {booking.RejectReason}");

        TempData["Message"] = "Foglalás elutasítva, a vendég emailben értesült az indoklással.";
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!);
    }

    /// <summary>Jóváhagyott/függő foglalás törlése a partner által (pl. vendég kérésére).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? returnUrl)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var booking = await _db.Bookings.FirstOrDefaultAsync(b =>
            b.Id == id && b.WorkspaceId == workspaceId
            && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed));
        if (booking is null) return NotFound();

        booking.Status = BookingStatus.Cancelled;
        booking.DecidedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _log.InfoAsync("CalendarController.Cancel", "Cancel", $"Foglalás törölve: #{booking.Id}.");
        TempData["Message"] = "Foglalás törölve — az időszak újra szabad.";
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddBlock(int apartmentId, DateOnly start, DateOnly endInclusive, string? note, string? returnUrl)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var apartment = await _db.Apartments.FirstOrDefaultAsync(a => a.Id == apartmentId && a.WorkspaceId == workspaceId);
        if (apartment is null) return NotFound();

        if (endInclusive < start)
        {
            TempData["Error"] = "A zárolás vége nem lehet a kezdete előtt.";
        }
        else
        {
            _db.CalendarBlocks.Add(new CalendarBlock
            {
                WorkspaceId = workspaceId,
                ApartmentId = apartmentId,
                StartDate = start,
                EndDate = endInclusive.AddDays(1), // tárolás exkluzív véggel
                Note = note?.Trim()
            });
            await _db.SaveChangesAsync();
            await _log.InfoAsync("CalendarController.AddBlock", "Create",
                $"Kézi zárolás: apartman #{apartmentId}, {start}–{endInclusive}.");
            TempData["Message"] = "Zárolás felvéve — az időszak nem foglalható.";
        }

        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBlock(int id, string? returnUrl)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var block = await _db.CalendarBlocks.FirstOrDefaultAsync(x => x.Id == id && x.WorkspaceId == workspaceId);
        if (block is null) return NotFound();

        if (block.IsExternal)
        {
            TempData["Error"] = "Ez a zárolás egy külső naptárból érkezett — a csatornánál kell lemondani a foglalást.";
            return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!);
        }

        _db.CalendarBlocks.Remove(block);
        await _db.SaveChangesAsync();
        await _log.InfoAsync("CalendarController.DeleteBlock", "Delete", $"Zárolás törölve: #{id}.");
        TempData["Message"] = "Zárolás törölve.";
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!);
    }
}
