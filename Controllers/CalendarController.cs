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
public partial class CalendarController : Controller
{
    private readonly AppDbContext _db;
    private readonly IActivityLogger _log;
    private readonly BookingMailer _mailer;
    private readonly BookingEngine _engine;
    private readonly CurrentWorkspaceService _workspace;
    private readonly RoomAssignmentService _rooms;

    public CalendarController(AppDbContext db, IActivityLogger log, BookingMailer mailer, BookingEngine engine,
        CurrentWorkspaceService workspace, RoomAssignmentService rooms)
    {
        _db = db;
        _log = log;
        _mailer = mailer;
        _engine = engine;
        _workspace = workspace;
        _rooms = rooms;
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
                .Include(a => a.Property)
                .OrderBy(a => a.Name)
                .ToListAsync()
        };

        vm.PendingBookings = await _db.Bookings
            .Where(b => b.WorkspaceId == workspaceId && b.Status == BookingStatus.Pending)
            .Include(b => b.Apartment).ThenInclude(a => a!.Property)
            .Include(b => b.RoomUnits).ThenInclude(x => x.RoomUnit)
            .OrderBy(b => b.StartDate)
            .ToListAsync();

        vm.Selected = vm.Apartments.FirstOrDefault(a => a.Id == apartmentId) ?? vm.Apartments.FirstOrDefault();
        if (vm.Selected is null) return View(vm);

        // A szabály kell a "kiadható-e" jelöléshez, az árszabályok a napi árakhoz
        // (az új időszakos árszabályok a szálláshelyen élnek).
        await _db.Entry(vm.Selected).Reference(a => a.AvailabilityRule).LoadAsync();
        await _db.Entry(vm.Selected).Reference(a => a.PriceRule).Query().Include(r => r.Items).LoadAsync();
        await _db.Entry(vm.Selected).Reference(a => a.Property).Query()
            .Include(p => p.RatePlans).ThenInclude(r => r.OccupancyPrices).LoadAsync();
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
            .Include(b => b.RoomUnits).ThenInclude(x => x.RoomUnit)
            .OrderBy(b => b.StartDate)
            .ToListAsync();

        // Szobaszámos szobatípusnál: a típus szobái és foglalásonként a kiosztható (szabad) szobák.
        vm.Rooms = await _db.RoomUnits.AsNoTracking()
            .Where(r => r.ApartmentId == vm.Selected.Id && r.IsActive)
            .OrderBy(r => r.SortOrder)
            .ToListAsync();
        if (vm.Rooms.Count > 0)
            vm.FreeRooms = await _rooms.FreeRoomsForAsync(vm.Selected.Id, vm.MonthBookings);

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
                              || BookingEngine.HasDayOverride(BookingEngine.PlansOf(vm.Selected), vm.Selected.Id, d)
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

    /// <summary>
    /// Tömeges árszerkesztés szabály létrehozása nélkül: ugyanazok a mezők, mint az árszabálynál
    /// (létszám szerinti árak, min/max fő, min/max éjszaka, előfoglalás, rés-kitöltés), de a
    /// beállítás közvetlenül a kijelölt napokra íródik, napi felülírásként
    /// (<see cref="RatePlan.IsDayOverride"/>). Ezek a varázsló Árak táblázatában nem jelennek meg;
    /// ahol egy napra van ilyen, ott a normál szabályok arra a napra nem számítanak. Egy nap újbóli
    /// szerkesztése felülírja a korábbi beállítását. <paramref name="clear"/> esetén a kijelölt
    /// napok felülírásai törlődnek, és a napok visszaállnak a szabály szerinti árra.
    /// Az egynapos egyedi ár (<see cref="DayPrice"/>) is törlődik az érintett napokról, különben
    /// az erősebb lenne a most megadott árnál.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveBulkDayPrices(int apartmentId, WizardRatePlanDto plan, bool clear, string? returnUrl)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var redirect = LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!);

        var apartment = await _db.Apartments.FirstOrDefaultAsync(a => a.Id == apartmentId && a.WorkspaceId == workspaceId);
        if (apartment?.PropertyId is not int propertyId) return NotFound();

        var template = BulkPlanFrom(propertyId, apartmentId, plan, requirePrices: !clear, out var error);
        if (template is null)
        {
            TempData["Error"] = error;
            return redirect;
        }
        if (plan.EndDate.DayNumber - plan.StartDate.DayNumber > 730)
        {
            TempData["Error"] = "Egyszerre legfeljebb két évnyi időszak szerkeszthető.";
            return redirect;
        }

        // Az érintett napok: a tartomány kijelölt naptípusú napjai (a szabályokkal azonos logika).
        var affected = new SortedSet<DateOnly>();
        for (var d = plan.StartDate; d <= plan.EndDate; d = d.AddDays(1))
            if (template.AppliesTo(d)) affected.Add(d);
        if (affected.Count == 0)
        {
            TempData["Error"] = "A megadott időszakban nincs a kijelölt napokra eső nap.";
            return redirect;
        }

        // A meglévő felülírásokból kivágjuk az érintett napokat: a megmaradó, összefüggő
        // napsorozatok az eredeti beállítással új darabként élnek tovább.
        var overlapping = await _db.RatePlans.Include(r => r.OccupancyPrices)
            .Where(r => r.IsDayOverride && r.ApartmentId == apartmentId
                        && r.StartDate <= plan.EndDate && r.EndDate >= plan.StartDate)
            .ToListAsync();
        var clearedDays = 0;
        foreach (var old in overlapping)
        {
            var kept = new List<DateOnly>();
            for (var d = old.StartDate; d <= old.EndDate; d = d.AddDays(1))
            {
                if (!old.AppliesTo(d)) continue;
                if (affected.Contains(d)) clearedDays++;
                else kept.Add(d);
            }
            foreach (var (from, to) in Runs(kept))
                _db.RatePlans.Add(CloneOverride(old, from, to));
            _db.RatePlans.Remove(old);
        }

        var dayPrices = await _db.DayPrices
            .Where(p => p.ApartmentId == apartmentId && p.Date >= plan.StartDate && p.Date <= plan.EndDate)
            .ToListAsync();
        _db.DayPrices.RemoveRange(dayPrices.Where(p => affected.Contains(p.Date)));

        if (!clear)
        {
            foreach (var (from, to) in Runs(affected))
                _db.RatePlans.Add(CloneOverride(template, from, to));
        }

        await _db.SaveChangesAsync();
        if (clear)
        {
            await _log.InfoAsync("CalendarController.SaveBulkDayPrices", "Delete",
                $"Tömeges árszerkesztés törlése: apartman #{apartmentId}, {plan.StartDate}–{plan.EndDate}, {clearedDays} nap.");
            TempData["Message"] = $"{affected.Count} nap visszaállítva a szabály szerinti árra.";
        }
        else
        {
            await _log.InfoAsync("CalendarController.SaveBulkDayPrices", "Update",
                $"Tömeges árszerkesztés: apartman #{apartmentId}, {plan.StartDate}–{plan.EndDate}, {affected.Count} nap.");
            TempData["Message"] = $"{affected.Count} nap ára és feltételei frissítve.";
        }
        return redirect;
    }

    /// <summary>
    /// Tömeges árazás "Új árszabály" módja: árszabály létrehozása egy adott szobára a naptárból —
    /// ugyanazokat a mezőket tölti ki, mint a varázsló Árak lépésének popupja (ld.
    /// PropertiesController.SaveRates). A meglévő szabályok szerkesztése/törlése továbbra is ott,
    /// a táblázatban történik.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveBulkPricing(int apartmentId, WizardRatePlanDto plan, string? returnUrl)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var redirect = LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!);

        var apartment = await _db.Apartments.FirstOrDefaultAsync(a => a.Id == apartmentId && a.WorkspaceId == workspaceId);
        if (apartment?.PropertyId is not int propertyId) return NotFound();

        // Hatókör: csak erre a szobára, vagy (üres ApartmentId) a szálláshely minden szobájára.
        var scopeId = plan.ApartmentId;
        if (scopeId is int sid && sid != apartmentId
            && !await _db.Apartments.AnyAsync(a => a.Id == sid && a.PropertyId == propertyId))
            scopeId = apartmentId;

        var built = BulkPlanFrom(propertyId, apartmentId, plan, requirePrices: true, out var error);
        if (built is null)
        {
            TempData["Error"] = error;
            return redirect;
        }
        built.ApartmentId = scopeId;

        if (plan.Id > 0)
        {
            // Meglévő szabály módosítása (a varázsló táblázatában is ugyanez a szabály változik).
            var existing = await _db.RatePlans.Include(r => r.OccupancyPrices)
                .FirstOrDefaultAsync(r => r.Id == plan.Id && r.PropertyId == propertyId && !r.IsDayOverride);
            if (existing is null) return NotFound();

            existing.ApartmentId = built.ApartmentId;
            existing.StartDate = built.StartDate;
            existing.EndDate = built.EndDate;
            existing.Days = built.Days;
            existing.MinNights = built.MinNights;
            existing.AllowGapFill = built.AllowGapFill;
            existing.MaxNights = built.MaxNights;
            existing.MinLeadDays = built.MinLeadDays;
            existing.MaxLeadDays = built.MaxLeadDays;
            existing.MinOccupancy = built.MinOccupancy;
            existing.MaxOccupancy = built.MaxOccupancy;
            existing.OccupancyPrices.Clear();
            foreach (var op in built.OccupancyPrices) existing.OccupancyPrices.Add(op);

            await _db.SaveChangesAsync();
            await _log.InfoAsync("CalendarController.SaveBulkPricing", "Update",
                $"Árszabály módosítva a naptárból: #{existing.Id}, {existing.StartDate}–{existing.EndDate}.");
            TempData["Message"] = "Árszabály módosítva.";
            return redirect;
        }

        _db.RatePlans.Add(built);
        await _db.SaveChangesAsync();
        await _log.InfoAsync("CalendarController.SaveBulkPricing", "Create",
            $"Tömeges árazás: apartman #{apartmentId}, {built.StartDate}–{built.EndDate}.");
        TempData["Message"] = "Árszabály létrehozva.";
        return redirect;
    }

    /// <summary>Egy árszabály törlése a naptár tömeges árazás popupjából (a varázsló táblázatából
    /// is eltűnik). Napi felülírást nem töröl — azokat a "Vissza a szabály szerinti árra" kezeli.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRatePlan(int apartmentId, [FromForm(Name = "Plan.Id")] int planId, string? returnUrl)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var redirect = LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!);

        var apartment = await _db.Apartments.FirstOrDefaultAsync(a => a.Id == apartmentId && a.WorkspaceId == workspaceId);
        if (apartment?.PropertyId is not int propertyId) return NotFound();

        var plan = await _db.RatePlans.FirstOrDefaultAsync(r => r.Id == planId && r.PropertyId == propertyId && !r.IsDayOverride);
        if (plan is null) return NotFound();

        _db.RatePlans.Remove(plan);
        await _db.SaveChangesAsync();
        await _log.InfoAsync("CalendarController.DeleteRatePlan", "Delete",
            $"Árszabály törölve a naptárból: #{planId}, {plan.StartDate}–{plan.EndDate}.");
        TempData["Message"] = "Árszabály törölve.";
        return redirect;
    }

    /// <summary>
    /// Az adott napon a szobára ténylegesen érvényes szabály (vagy napi felülírás) azonosítója —
    /// a tömeges árazás popup ebből tölti ki előre a mezőket. Ugyanaz a sorrend, mint az
    /// árazásnál: napi felülírás → szoba-specifikus → szűkebb időszak.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> EffectivePlan(int apartmentId, DateOnly date)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var apartment = await _db.Apartments.FirstOrDefaultAsync(a => a.Id == apartmentId && a.WorkspaceId == workspaceId);
        if (apartment?.PropertyId is not int propertyId) return NotFound();

        var plans = await _db.RatePlans
            .Where(r => r.PropertyId == propertyId && (r.ApartmentId == null || r.ApartmentId == apartmentId)
                        && r.StartDate <= date && r.EndDate >= date)
            .ToListAsync();
        var overridden = BookingEngine.HasDayOverride(plans, apartmentId, date);
        var best = plans
            .Where(r => r.AppliesTo(date) && (!overridden || r.IsDayOverride))
            .OrderByDescending(r => r.ApartmentId is not null)
            .ThenBy(r => r.RangeDays)
            .FirstOrDefault();
        return Json(new { id = best?.Id });
    }

    /// <summary>A tömeges árazás popup űrlapjából épített (még nem mentett) szabály, vagy null
    /// és hibaüzenet, ha az űrlap hibás.</summary>
    private static RatePlan? BulkPlanFrom(int propertyId, int apartmentId, WizardRatePlanDto plan, bool requirePrices, out string? error)
    {
        error = null;
        if (plan.EndDate < plan.StartDate) error = "A záró dátum nem lehet a kezdő dátum előtt.";
        else if ((plan.Days & (int)RuleDays.All) == 0) error = "Legalább egy napot ki kell jelölni.";
        else if (requirePrices && plan.MaxOccupancy < Math.Max(1, plan.MinOccupancy)) error = "A max. létszám nem lehet kisebb a minimumnál.";
        else if (requirePrices && !plan.Prices.Any(x => x.GuestCount >= plan.MinOccupancy && x.GuestCount <= plan.MaxOccupancy && x.Price > 0))
            error = "Legalább egy létszámhoz meg kell adni árat.";
        if (error is not null) return null;

        var rule = new RatePlan
        {
            PropertyId = propertyId,
            ApartmentId = apartmentId,
            StartDate = plan.StartDate,
            EndDate = plan.EndDate,
            Days = (RuleDays)(plan.Days & (int)RuleDays.All),
            MinNights = Math.Clamp(plan.MinNights, 1, 365),
            AllowGapFill = plan.AllowGapFill,
            MaxNights = plan.MaxNights is int mn ? Math.Clamp(mn, 1, 365) : null,
            MinLeadDays = Math.Clamp(plan.MinLeadDays, 0, 365),
            MaxLeadDays = plan.MaxLeadDays is int ml ? Math.Clamp(ml, 1, 730) : null,
            MinOccupancy = Math.Max(1, plan.MinOccupancy),
            MaxOccupancy = Math.Max(Math.Max(1, plan.MinOccupancy), plan.MaxOccupancy)
        };

        foreach (var priceDto in plan.Prices)
        {
            if (priceDto.GuestCount < rule.MinOccupancy || priceDto.GuestCount > rule.MaxOccupancy) continue;
            if (priceDto.Price <= 0) continue;
            rule.OccupancyPrices.Add(new RatePlanOccupancyPrice
            {
                GuestCount = priceDto.GuestCount,
                Price = priceDto.Price,
                GapFillSurchargePercent = rule.AllowGapFill && priceDto.GapFillSurchargePercent > 0
                    ? Math.Clamp(priceDto.GapFillSurchargePercent.Value, 0, 500) : null
            });
        }
        return rule;
    }

    /// <summary>Egy szabály beállításainak másolata napi felülírásként a [from, to] napokra.</summary>
    private static RatePlan CloneOverride(RatePlan source, DateOnly from, DateOnly to)
    {
        var copy = new RatePlan
        {
            PropertyId = source.PropertyId,
            ApartmentId = source.ApartmentId,
            IsDayOverride = true,
            StartDate = from,
            EndDate = to,
            Days = RuleDays.All,
            MinNights = source.MinNights,
            AllowGapFill = source.AllowGapFill,
            MaxNights = source.MaxNights,
            MinLeadDays = source.MinLeadDays,
            MaxLeadDays = source.MaxLeadDays,
            MinOccupancy = source.MinOccupancy,
            MaxOccupancy = source.MaxOccupancy
        };
        foreach (var op in source.OccupancyPrices)
            copy.OccupancyPrices.Add(new RatePlanOccupancyPrice
            {
                GuestCount = op.GuestCount,
                Price = op.Price,
                GapFillSurchargePercent = op.GapFillSurchargePercent
            });
        return copy;
    }

    /// <summary>Rendezett napokból az egymást követő napok összefüggő [from, to] sorozatai.</summary>
    private static IEnumerable<(DateOnly From, DateOnly To)> Runs(IEnumerable<DateOnly> sortedDays)
    {
        DateOnly? from = null, prev = null;
        foreach (var d in sortedDays)
        {
            if (prev is DateOnly p && d == p.AddDays(1)) { prev = d; continue; }
            if (from is DateOnly f) yield return (f, prev!.Value);
            from = prev = d;
        }
        if (from is DateOnly last) yield return (last, prev!.Value);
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
        // Szobaszámos szobatípusnál a hiányzó szobák automatikusan kiosztódnak (később módosítható).
        var assigned = await _rooms.AutoAssignAsync(booking);
        await _db.SaveChangesAsync();

        await _mailer.SendAsync(booking, EmailTemplateType.BookingConfirmed);
        await _log.InfoAsync("CalendarController.Approve", "Confirm",
            $"Foglalás jóváhagyva: {booking.BookingNumber} (#{booking.Id}, {booking.LastName} {booking.FirstName}, {booking.StartDate}–{booking.EndDate}).");

        return Done(returnUrl,
            "Foglalás jóváhagyva, a vendég emailben értesült. A takarítási blokk bekerült a naptárba."
            + (assigned.Assigned.Count > 0 ? $" Kiosztott szoba: {string.Join(", ", assigned.Assigned)}." : ""),
            assigned.Missing > 0
                ? $"{assigned.Missing} szobát nem lehetett automatikusan kiosztani, mert az időszakra nincs szabad szoba ebből a típusból. A foglalás részleteinél kézzel rendelhetsz hozzá szobát."
                : null);
    }

    // ---------- Szobák kiosztása (szobaszámos szobatípusnál) ----------

    /// <summary>A foglalás szobáinak kézi beállítása a nap-panelből (a teljes lista cseréje;
    /// üres lista = a hozzárendelés törlése).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignRooms(int id, List<int> roomUnitIds, string? returnUrl)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var back = Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!;

        var booking = await _db.Bookings.FirstOrDefaultAsync(b =>
            b.Id == id && b.WorkspaceId == workspaceId
            && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed));
        if (booking is null) return NotFound();

        var error = await _rooms.AssignAsync(booking, roomUnitIds);
        if (error is not null)
            return Done(back, null, error);
        await _db.SaveChangesAsync();

        var names = await _db.BookingRoomUnits.Where(x => x.BookingId == id)
            .OrderBy(x => x.RoomUnit!.SortOrder).Select(x => x.RoomUnit!.Name).ToListAsync();
        await _log.InfoAsync("CalendarController.AssignRooms", "Update",
            $"Szobakiosztás: {booking.BookingNumber} (#{booking.Id}) → {(names.Count > 0 ? string.Join(", ", names) : "nincs szoba")}.");
        return Done(back, names.Count > 0
            ? $"Szoba hozzárendelve: {string.Join(", ", names)}."
            : "A szoba-hozzárendelés törölve.");
    }

    /// <summary>A foglalás hiányzó szobáinak automatikus kiosztása (az első szabad szobákkal).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AutoAssignRooms(int id, string? returnUrl)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var back = Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!;

        var booking = await _db.Bookings.FirstOrDefaultAsync(b =>
            b.Id == id && b.WorkspaceId == workspaceId
            && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed));
        if (booking is null) return NotFound();

        var result = await _rooms.AutoAssignAsync(booking);
        await _db.SaveChangesAsync();

        if (result.Assigned.Count > 0)
            await _log.InfoAsync("CalendarController.AutoAssignRooms", "Update",
                $"Automatikus szobakiosztás: {booking.BookingNumber} (#{booking.Id}) → {string.Join(", ", result.Assigned)}.");
        return Done(back,
            result.Assigned.Count > 0 ? $"Kiosztott szoba: {string.Join(", ", result.Assigned)}."
            : result.Missing > 0 ? null : "A foglalásnak már minden szobája ki van osztva.",
            result.Missing > 0 ? "Erre az időszakra nincs több szabad szoba ebből a típusból." : null);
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
    public async Task<IActionResult> Cancel(int id, decimal? refundAmount, string? returnUrl,
        [FromServices] StripeConnectService connect)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var back = Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!;

        var booking = await _db.Bookings
            .Include(b => b.Apartment).ThenInclude(a => a!.Property).ThenInclude(p => p!.HostUnit)
            .Include(b => b.Workspace)
            .FirstOrDefaultAsync(b =>
                b.Id == id && b.WorkspaceId == workspaceId
                && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed));
        if (booking is null) return NotFound();

        // Kártyával kifizetett foglalás: a partner lemondásakor alapból a teljes befizetett
        // összeg visszajár (nem a vendég hibája), de az összeg kézzel felülírható.
        var refundable = booking.PaidAmount - booking.RefundedAmount;
        var refunded = 0m;
        if (refundable > 0)
        {
            var amount = Math.Clamp(refundAmount ?? refundable, 0, refundable);
            if (amount > 0)
            {
                var payment = await connect.PaymentForAsync(booking);
                if (payment is null)
                {
                    TempData["Error"] = "Ehhez a foglaláshoz nem található online fizetés, így a visszatérítés nem indítható.";
                    return LocalRedirect(back);
                }
                try
                {
                    refunded = await connect.RefundAsync(payment, amount, $"Partner lemondása – {booking.BookingNumber}");
                }
                catch (Stripe.StripeException ex)
                {
                    await _log.ErrorAsync("CalendarController.Cancel", "RefundError", $"Visszatérítés sikertelen: #{booking.Id}", ex);
                    TempData["Error"] = "A visszatérítés nem sikerült, ezért a foglalást nem töröltük: " + ex.StripeError?.Message;
                    return LocalRedirect(back);
                }
            }
        }

        var now = DateTime.UtcNow;
        booking.Status = BookingStatus.Cancelled;
        booking.DecidedAtUtc = now;
        booking.CancelledAtUtc = now;
        booking.CancelledByGuest = false;
        booking.RefundedAmount += refunded;
        if (booking.PaidAmount > 0) booking.CancellationFee = booking.PaidAmount - booking.RefundedAmount;
        await _db.SaveChangesAsync();

        var currency = booking.Apartment?.Property?.Currency ?? Currency.HUF;
        if (booking.PaidAmount > 0)
            await _mailer.SendAsync(booking, EmailTemplateType.BookingCancelled);
        await _log.InfoAsync("CalendarController.Cancel", "Cancel",
            $"Foglalás törölve: #{booking.Id}" + (refunded > 0 ? $", visszatérítve {Labels.FormatMoney(refunded, currency)}." : "."));
        TempData["Message"] = booking.PaidAmount > 0
            ? $"Foglalás törölve — az időszak újra szabad. Visszatérítve: {Labels.FormatMoney(refunded, currency)}, a vendég emailben értesült."
            : "Foglalás törölve — az időszak újra szabad.";
        return LocalRedirect(back);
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
