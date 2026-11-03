using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>
/// Kézi foglalásrögzítés a naptárból (telefonos/emailes megkeresés, másik csatorna): a partner
/// beírja a vendég adatait, a rendszer kiszámolja az árat (átírható), ellenőrzi a szabad
/// készletet, és szobaszámos szobatípusnál konkrét szobát rendel a foglaláshoz.
/// </summary>
public partial class CalendarController
{
    /// <summary>Élő előnézet a rögzítő űrlaphoz: szabad egységek és szobák, szabály-ellenőrzés, kalkulált ár.</summary>
    [HttpGet]
    public async Task<IActionResult> ManualQuote([FromQuery] ManualBookingDto dto)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var apartment = await LoadForManualAsync(dto.ApartmentId, workspaceId);
        if (apartment is null) return NotFound();

        var q = await ManualQuoteAsync(apartment, dto);
        var currency = apartment.Property?.Currency ?? Currency.HUF;
        return Json(new
        {
            ok = q.Error is null,
            error = q.Error,
            ruleError = q.RuleError,
            priceError = q.PriceError,
            nights = q.Nights,
            unitCount = Math.Max(1, apartment.UnitCount),
            available = q.Available,
            hasRooms = q.HasRooms,
            freeRooms = q.FreeRooms.Select(r => new { id = r.Id, name = r.Name }),
            total = q.Total,
            tax = q.Tax,
            totalText = q.Total is decimal t ? Labels.FormatMoney(t, currency) : null,
            taxText = q.Tax is decimal x && x > 0 ? Labels.FormatMoney(x, currency) : null,
            estimated = q.Estimated,
            ignoresRules = q.IgnoresRules,
            freeChildAgeLimit = apartment.Property?.FreeChildAgeLimit
        });
    }

    /// <summary>A kézi foglalás mentése (AJAX). Hibánál JSON-ban adja vissza az okot, hogy az űrlap nyitva maradjon.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBooking(ManualBookingDto dto)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var apartment = await LoadForManualAsync(dto.ApartmentId, workspaceId);
        if (apartment is null) return NotFound();

        IActionResult Fail(string message) => Json(new { ok = false, error = message });

        if (string.IsNullOrWhiteSpace(dto.LastName) || string.IsNullOrWhiteSpace(dto.FirstName))
            return Fail("Add meg a vendég vezeték- és keresztnevét.");
        if (dto.Adults < 1) return Fail("Legalább egy felnőtt vendég szükséges.");
        if (!string.IsNullOrWhiteSpace(dto.Email) && !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(dto.Email.Trim()))
            return Fail("Az email-cím formátuma hibás.");
        var unitCount = Math.Max(1, apartment.UnitCount);
        if (dto.Units < 1 || dto.Units > unitCount)
            return Fail($"Ebből a szobatípusból 1–{unitCount} egység foglalható.");

        var q = await ManualQuoteAsync(apartment, dto);
        if (q.Error is not null) return Fail(q.Error);
        if (q.Available < dto.Units)
            return Fail(q.Available == 0
                ? "Erre az időszakra nincs szabad egység ebből a szobatípusból (foglalás vagy zárolás miatt)."
                : $"Erre az időszakra csak {q.Available} szabad egység van ebből a szobatípusból.");
        if (q.RuleError is not null && !dto.IgnoreRules)
            return Fail(q.RuleError + " Ha mégis rögzíteni szeretnéd, jelöld be a „Foglalási szabályok figyelmen kívül hagyása” lehetőséget.");

        var total = dto.TotalPrice ?? q.Total;
        if (total is null || total < 0)
            return Fail("Erre az időszakra a rendszer nem tud árat számolni" + (q.PriceError is null ? "" : $" ({q.PriceError.TrimEnd('.')})") + " — add meg a szállásdíjat kézzel.");
        var tax = Math.Max(0, dto.TouristTaxAmount ?? q.Tax ?? 0);

        // Kézzel választott szobák: legfeljebb a foglalt egységek száma, és mind szabad legyen.
        var roomIds = dto.RoomUnitIds.Where(id => id > 0).Distinct().ToList();
        if (roomIds.Count > dto.Units)
            return Fail($"Legfeljebb {dto.Units} szoba választható ehhez a foglaláshoz.");
        var freeIds = q.FreeRooms.Select(r => r.Id).ToHashSet();
        if (roomIds.Any(id => !freeIds.Contains(id)))
            return Fail("A kiválasztott szoba erre az időszakra már egy másik foglalásé.");

        var booking = new Booking
        {
            WorkspaceId = workspaceId,
            ApartmentId = apartment.Id,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Adults = dto.Adults,
            Children = Math.Max(0, dto.Children),
            FreeChildren = apartment.Property?.FreeChildAgeLimit is null ? 0 : Math.Max(0, dto.FreeChildren),
            Units = dto.Units,
            Status = BookingStatus.Confirmed,
            Source = Enum.IsDefined(dto.Source) && dto.Source != BookingSource.Direct ? dto.Source : BookingSource.Manual,
            TotalPrice = total.Value,
            TouristTaxAmount = tax,
            LastName = Trim(dto.LastName, 100),
            FirstName = Trim(dto.FirstName, 100),
            Email = Trim(dto.Email, 256),
            Phone = Trim(dto.Phone, 50),
            Country = string.IsNullOrWhiteSpace(dto.Country) ? "Magyarország" : Trim(dto.Country, 100),
            Zip = string.IsNullOrWhiteSpace(dto.Zip) ? null : Trim(dto.Zip, 20),
            City = Trim(dto.City, 120),
            Address = Trim(dto.Address, 200),
            Note = string.IsNullOrWhiteSpace(dto.Note) ? null : Trim(dto.Note, 2000),
            ArrivalWindow = string.IsNullOrWhiteSpace(dto.ArrivalWindow) ? null : Trim(dto.ArrivalWindow, 20),
            OfferLabel = "Kézi rögzítés",
            DecidedAtUtc = DateTime.UtcNow,
            // Takarítási pillanatkép, mint a jóváhagyásnál.
            CleaningMinutes = BookingEngine.EffectiveCleaningMinutes(apartment),
            CleaningTiming = BookingEngine.EffectiveCleaningTiming(apartment),
            CleaningOffsetMinutes = BookingEngine.EffectiveCleaningOffset(apartment)
        };
        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();

        // Szobák: a kiválasztottak, a hiányzók automatikusan.
        var roomNames = new List<string>();
        var missing = 0;
        if (q.HasRooms)
        {
            if (roomIds.Count > 0)
            {
                var error = await _rooms.AssignAsync(booking, roomIds);
                if (error is null) await _db.SaveChangesAsync();
            }
            var auto = await _rooms.AutoAssignAsync(booking);
            missing = auto.Missing;
            await _db.SaveChangesAsync();
            roomNames = await _db.BookingRoomUnits.Where(x => x.BookingId == booking.Id)
                .OrderBy(x => x.RoomUnit!.SortOrder).Select(x => x.RoomUnit!.Name).ToListAsync();
        }

        var emailed = false;
        if (dto.SendEmail && !string.IsNullOrWhiteSpace(booking.Email))
        {
            booking.Apartment = apartment;
            await _mailer.SendAsync(booking, EmailTemplateType.BookingConfirmed);
            emailed = true;
        }

        var currency = apartment.Property?.Currency ?? Currency.HUF;
        await _log.InfoAsync("CalendarController.CreateBooking", "Create",
            $"Kézi foglalás: {booking.BookingNumber} (#{booking.Id}, {booking.LastName} {booking.FirstName}, {apartment.Name}" +
            $"{(dto.Units > 1 ? $" × {dto.Units}" : "")}, {booking.StartDate}–{booking.EndDate}, {Labels.FormatMoney(booking.TotalPrice, currency)}" +
            $"{(roomNames.Count > 0 ? $", szoba: {string.Join(", ", roomNames)}" : "")}{(q.RuleError is not null ? ", szabály felülbírálva" : "")}).");

        TempData["Message"] = $"Foglalás rögzítve: {booking.LastName} {booking.FirstName}, {booking.StartDate:yyyy.MM.dd.} – {booking.EndDate:yyyy.MM.dd.} ({booking.BookingNumber})."
                              + (roomNames.Count > 0 ? $" Szoba: {string.Join(", ", roomNames)}." : "")
                              + (emailed ? " A vendég visszaigazoló emailt kapott." : "");
        if (missing > 0)
            TempData["Error"] = $"{missing} szobát nem lehetett kiosztani, mert erre az időszakra nincs több szabad szobaszám — a foglalás részleteinél pótolhatod.";

        return Json(new
        {
            ok = true,
            redirect = Url.Action(nameof(Index), new { apartmentId = apartment.Id, year = booking.StartDate.Year, month = booking.StartDate.Month })
        });
    }

    private static string Trim(string? value, int max)
    {
        var v = (value ?? string.Empty).Trim();
        return v.Length > max ? v[..max] : v;
    }

    private Task<Apartment?> LoadForManualAsync(int apartmentId, int workspaceId) =>
        _db.Apartments
            .Include(a => a.AvailabilityRule)
            .Include(a => a.PriceRule).ThenInclude(r => r!.Items)
            .Include(a => a.Property).ThenInclude(p => p!.RatePlans).ThenInclude(r => r.OccupancyPrices)
            .Include(a => a.Property).ThenInclude(p => p!.TouristTax)
            .AsSplitQuery()
            .FirstOrDefaultAsync(a => a.Id == apartmentId && a.WorkspaceId == workspaceId);

    private sealed class ManualQuoteResult
    {
        public string? Error { get; set; }
        public string? RuleError { get; set; }
        public string? PriceError { get; set; }
        public int Nights { get; set; }
        public int Available { get; set; }
        public bool HasRooms { get; set; }
        public List<RoomUnit> FreeRooms { get; set; } = new();
        public decimal? Total { get; set; }
        public decimal? Tax { get; set; }
        public bool Estimated { get; set; }

        /// <summary>Az ár a foglalási szabályok (min./max. éj, előfoglalás) figyelmen kívül hagyásával készült.</summary>
        public bool IgnoresRules { get; set; }
    }

    /// <summary>
    /// Szállásdíj éjszakánként a szabályok tartózkodás-feltételei nélkül: napi egyedi ár, különben
    /// az éjszakára és létszámra érvényes árszabály ára (örökölt árszabálynál a hónap-alapú ár).
    /// null, ha valamelyik éjszakának egyáltalán nincs ára.
    /// </summary>
    private static decimal? LenientPrice(Apartment apartment, DateOnly start, DateOnly end, int adults, int children,
        IReadOnlyDictionary<DateOnly, decimal> dayPrices)
    {
        var plans = BookingEngine.PlansOf(apartment);
        var guests = Math.Max(1, adults + children);
        var total = 0m;
        for (var d = start; d < end; d = d.AddDays(1))
        {
            decimal? night;
            if (dayPrices.TryGetValue(d, out var custom)) night = custom;
            else if (plans.Count > 0) night = BookingEngine.PlanFor(plans, apartment.Id, d, guests)?.PriceFor(guests);
            else
            {
                night = BookingEngine.NightPrice(apartment.PriceRule, d);
                if (night is decimal n && apartment.PriceMode == PriceMode.PerPerson) night = n * guests;
            }
            if (night is null) return null;
            total += night.Value;
        }
        return total;
    }

    /// <summary>IFA a <see cref="BookingEngine.QuoteStay"/> logikájával (a gyerekek mentesek).</summary>
    private static decimal TouristTaxFor(TouristTax? tax, DateOnly start, DateOnly end, int adults, decimal accommodation)
    {
        if (tax is null || !tax.IsActive) return 0;
        if (tax.Mode == TouristTaxMode.PerPersonPerNight)
        {
            var nights = 0;
            for (var d = start; d < end; d = d.AddDays(1))
                if (tax.AppliesOn(d)) nights++;
            return tax.Amount * Math.Max(0, adults) * nights;
        }
        return tax.AppliesOn(start) || tax.AppliesOn(end.AddDays(-1))
            ? Math.Round(accommodation * tax.Amount / 100m, 0)
            : 0;
    }

    /// <summary>
    /// Szabad készlet, szabály-ellenőrzés és ár a kézi foglaláshoz. Több egységnél a létszám
    /// egyenlően oszlik el az egységek között, és egy egység ára szorzódik — ez becslés, a
    /// partner az űrlapon átírhatja.
    /// </summary>
    private async Task<ManualQuoteResult> ManualQuoteAsync(Apartment apartment, ManualBookingDto dto)
    {
        var q = new ManualQuoteResult();
        if (dto.EndDate <= dto.StartDate)
        {
            q.Error = "A távozás napja az érkezés után kell legyen.";
            return q;
        }
        if (dto.EndDate.DayNumber - dto.StartDate.DayNumber > 365)
        {
            q.Error = "Egy foglalás legfeljebb 365 éjszakás lehet.";
            return q;
        }
        q.Nights = dto.EndDate.DayNumber - dto.StartDate.DayNumber;
        var units = Math.Clamp(dto.Units, 1, Math.Max(1, apartment.UnitCount));
        var adults = Math.Max(1, dto.Adults);
        var children = Math.Max(0, dto.Children);
        var freeChildren = apartment.Property?.FreeChildAgeLimit is null ? 0 : Math.Max(0, dto.FreeChildren);

        q.Available = await _engine.AvailableUnitsAsync(apartment, dto.StartDate, dto.EndDate);

        // Egy egységre jutó létszám (felfelé kerekítve) — a szabályok és az ár ehhez igazodnak.
        int PerUnit(int n) => (n + units - 1) / units;
        var unitAdults = Math.Max(1, PerUnit(adults));
        var unitChildren = PerUnit(children);
        var unitFree = PerUnit(freeChildren);

        q.RuleError = await _engine.ValidateStayAsync(apartment, dto.StartDate, dto.EndDate, unitAdults + unitChildren);
        var gapFill = q.RuleError is null
                      && await _engine.IsGapFillEligibleAsync(apartment, dto.StartDate, dto.EndDate, unitAdults + unitChildren);
        var dayPrices = await _engine.DayPricesAsync(apartment.Id, dto.StartDate, dto.EndDate);
        var quote = BookingEngine.QuoteStay(apartment, BookingEngine.PlansOf(apartment), apartment.Property?.TouristTax,
            dto.StartDate, dto.EndDate, unitAdults, unitChildren, unitFree, dayPrices, isGapFillStay: gapFill);
        if (quote.Ok)
        {
            q.Total = quote.AccommodationTotal * units;
            q.Tax = quote.TouristTaxAmount * units;
            q.Estimated = units > 1;
        }
        else if (LenientPrice(apartment, dto.StartDate, dto.EndDate, unitAdults, unitChildren, dayPrices) is decimal lenient)
        {
            // A szabályok (min./max. éj, előfoglalás) sértik a foglalást, de minden éjszakának van
            // ára — felülbíráláshoz így is legyen kalkulált ár (a partner átírhatja).
            q.Total = lenient * units;
            q.Tax = TouristTaxFor(apartment.Property?.TouristTax, dto.StartDate, dto.EndDate, unitAdults, lenient) * units;
            q.Estimated = units > 1;
            q.IgnoresRules = true;
        }
        else
        {
            q.PriceError = quote.Error;
        }

        q.HasRooms = await _db.RoomUnits.AnyAsync(r => r.ApartmentId == apartment.Id && r.IsActive);
        if (q.HasRooms)
        {
            var probe = new Booking { Id = 0, ApartmentId = apartment.Id, StartDate = dto.StartDate, EndDate = dto.EndDate };
            q.FreeRooms = (await _rooms.FreeRoomsForAsync(apartment.Id, new[] { probe }))[0];
        }
        return q;
    }
}
