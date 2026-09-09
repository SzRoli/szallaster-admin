using foglalas.Data;
using foglalas.Models;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Services;

/// <summary>Egy éjszaka ártípusa — az árszabály melyik napi ára vonatkozik rá.</summary>
public enum DayKind
{
    Weekday = 0,
    Friday = 1,
    Saturday = 2,
    Sunday = 3,
    Holiday = 4,
    PreHoliday = 5,
    PostHoliday = 6
}

/// <summary>Egy sor a tételes árbontásban (pl. „2 hétköznap × 10 000 Ft”).</summary>
public record QuoteLine(string Label, int Count, decimal UnitPrice)
{
    public decimal Total => Count * UnitPrice;
}

/// <summary>
/// Tételes árkalkuláció egy tartózkodásra: napi árak ártípusonként csoportosítva,
/// idegenforgalmi adó külön soron, végösszeg.
/// </summary>
public class StayQuote
{
    public List<QuoteLine> Lines { get; } = new();

    /// <summary>Szállásdíj összesen (IFA nélkül).</summary>
    public decimal AccommodationTotal { get; set; }

    /// <summary>Idegenforgalmi adó összege.</summary>
    public decimal TouristTaxAmount { get; set; }

    /// <summary>Az IFA-t fizető vendégek száma (mentességi korhatár felettiek).</summary>
    public int TaxableGuests { get; set; }

    /// <summary>Összes vendég (felnőtt + gyerek + díjmentes gyerek) — csak tájékoztató, az
    /// árba a díjmentes gyerek nem számít bele.</summary>
    public int TotalGuests { get; set; }

    public decimal GrandTotal => AccommodationTotal + TouristTaxAmount;

    /// <summary>null = foglalható; egyébként a hiba oka.</summary>
    public string? Error { get; set; }

    public bool Ok => Error is null;
}

/// <summary>
/// A foglalási motor: napi árak kalkulálása az árszabályokból, kiadhatóság a
/// naptár-szabályokból, ütközés-vizsgálat a foglalásokkal/zárolásokkal.
/// Egyetlen igazság-forrás — a publikus oldal, a foglalás és a partner-naptár is ezt hívja.
/// </summary>
public class BookingEngine
{
    private readonly AppDbContext _db;

    public BookingEngine(AppDbContext db)
    {
        _db = db;
    }

    // ---------- Nap-osztályozás (magyar ünnepnaptárral) ----------

    /// <summary>
    /// Egy éjszaka ártípusa. Erősorrend: ünnepnap > ünnepnap előtti nap >
    /// ünnepnap utáni nap > péntek > szombat > vasárnap > hétköznap.
    /// </summary>
    public static DayKind KindOf(DateOnly night)
    {
        if (HungarianHolidays.IsHoliday(night)) return DayKind.Holiday;
        if (HungarianHolidays.IsHoliday(night.AddDays(1))) return DayKind.PreHoliday;
        if (HungarianHolidays.IsHoliday(night.AddDays(-1))) return DayKind.PostHoliday;
        return night.DayOfWeek switch
        {
            DayOfWeek.Friday => DayKind.Friday,
            DayOfWeek.Saturday => DayKind.Saturday,
            DayOfWeek.Sunday => DayKind.Sunday,
            _ => DayKind.Weekday
        };
    }

    public static string KindLabel(DayKind kind) => kind switch
    {
        DayKind.Friday => "péntek",
        DayKind.Saturday => "szombat",
        DayKind.Sunday => "vasárnap",
        DayKind.Holiday => "ünnepnap",
        DayKind.PreHoliday => "ünnepnap előtti nap",
        DayKind.PostHoliday => "ünnepnap utáni nap",
        _ => "hétköznap"
    };

    // ---------- Időszakos árszabályok (RatePlan) ----------

    /// <summary>
    /// A napra vonatkozó árszabály kiválasztása: az egység-specifikus szabály erősebb
    /// a szálláshely-szintűnél; azonos szinten a szűkebb hónap-tartomány nyer (a
    /// szezonális felülírja az egész éveset); azonos szűkösségnél a magasabb
    /// (szigorúbb) napi ár érvényesül.
    /// null, ha a napot nem fedi aktív szabály — ilyenkor a nap nem foglalható.
    /// </summary>
    public static RatePlan? PlanFor(IEnumerable<RatePlan> plans, int apartmentId, DateOnly night)
    {
        RatePlan? best = null;
        foreach (var plan in plans)
        {
            if (!plan.IsActive || !plan.Covers(night)) continue;
            if (plan.ApartmentId is not null && plan.ApartmentId != apartmentId) continue;
            if (best is null) { best = plan; continue; }

            var bestSpecific = best.ApartmentId is not null;
            var planSpecific = plan.ApartmentId is not null;
            if (planSpecific != bestSpecific)
            {
                if (planSpecific) best = plan;
                continue;
            }
            if (plan.RangeMonths < best.RangeMonths) best = plan;
            else if (plan.RangeMonths == best.RangeMonths
                     && PlanNightPrice(plan, night) > PlanNightPrice(best, night)) best = plan;
        }
        return best;
    }

    /// <summary>Egy éjszaka ára az árszabályból, a nap ártípusa szerint (üres ártípus a hétköznapi árra esik vissza).</summary>
    public static decimal PlanNightPrice(RatePlan plan, DateOnly night)
    {
        // Az alap a nap napja szerinti ár (péntek/szombat/vasárnap/hétköznap)...
        var baseline = night.DayOfWeek switch
        {
            DayOfWeek.Friday => plan.FridayPrice ?? plan.WeekdayPrice,
            DayOfWeek.Saturday => plan.SaturdayPrice ?? plan.WeekdayPrice,
            DayOfWeek.Sunday => plan.SundayPrice ?? plan.WeekdayPrice,
            _ => plan.WeekdayPrice
        };
        // ...amit az ünnepnapi ártípus felülír, ha van rá ár.
        return KindOf(night) switch
        {
            DayKind.Holiday => plan.HolidayPrice ?? baseline,
            DayKind.PreHoliday => plan.PreHolidayPrice ?? baseline,
            DayKind.PostHoliday => plan.PostHolidayPrice ?? baseline,
            _ => baseline
        };
    }

    /// <summary>Egy szálláshely (és egység) összes szabálya — a hívó tölti be egyszer.</summary>
    public async Task<List<RatePlan>> RatePlansAsync(int propertyId) =>
        await _db.RatePlans.AsNoTracking()
            .Where(p => p.PropertyId == propertyId && p.IsActive)
            .ToListAsync();

    /// <summary>
    /// Tételes árkalkuláció egy tartózkodásra az időszakos árszabályokból:
    /// napi árak ártípus szerint csoportosítva, IFA külön soron, végösszeg.
    /// Ha nincsenek szabályok, a régi (hónap-alapú) árazásra esik vissza.
    /// A freeChildren (a szálláshely FreeChildAgeLimit-je alatti gyermekek száma) díjmentes —
    /// a fő/éj szorzóba nem számít bele, csak a vendéglétszám megjelenítésénél/kapacitásnál.
    /// </summary>
    public static StayQuote QuoteStay(Apartment unit, IReadOnlyList<RatePlan> plans, TouristTax? tax,
        DateOnly start, DateOnly end, int adults, int children, int freeChildren = 0,
        IReadOnlyDictionary<DateOnly, decimal>? dayPrices = null, DateOnly? bookedOn = null)
    {
        var quote = new StayQuote();
        if (end <= start)
        {
            quote.Error = "A távozás napja az érkezés után kell legyen.";
            return quote;
        }

        var nights = end.DayNumber - start.DayNumber;
        var today = bookedOn ?? DateOnly.FromDateTime(DateTime.Today);
        var hasPlans = plans.Count > 0;

        // Ártípusonként és egységáranként gyűjtünk (a napi egyedi ár külön sor).
        var buckets = new Dictionary<(string Label, decimal Price), int>();
        // A díjmentes gyermek (freeChildren) nem számít bele a fő/éj szorzóba.
        var guests = Math.Max(1, adults + children);

        for (var d = start; d < end; d = d.AddDays(1))
        {
            decimal price;
            string label;

            if (dayPrices is not null && dayPrices.TryGetValue(d, out var custom))
            {
                price = custom;
                label = "egyedi napi ár";
            }
            else if (hasPlans)
            {
                var plan = PlanFor(plans, unit.Id, d);
                if (plan is null)
                {
                    quote.Error = "A választott időszak egy részére nincs meghirdetett ár — nem foglalható.";
                    return quote;
                }

                var lead = d.DayNumber - today.DayNumber;
                if (start.DayNumber - today.DayNumber < plan.MinLeadDays)
                {
                    quote.Error = $"Ez az időszak legkésőbb az érkezés előtt {plan.MinLeadDays} nappal foglalható.";
                    return quote;
                }
                if (plan.MaxLeadDays is int maxLead && lead > maxLead)
                {
                    quote.Error = $"Ez az időszak legfeljebb {maxLead} nappal előre foglalható.";
                    return quote;
                }
                if (nights < plan.MinNights)
                {
                    quote.Error = $"Erre az időszakra minimum {plan.MinNights} éjszaka foglalható.";
                    return quote;
                }
                if (plan.MaxNights is int maxN && nights > maxN)
                {
                    quote.Error = $"Erre az időszakra maximum {maxN} éjszaka foglalható.";
                    return quote;
                }

                price = PlanNightPrice(plan, d);
                label = KindLabel(KindOf(d));
            }
            else
            {
                // Örökölt árazás: elnevezett (hónap-alapú) árszabály az egységen.
                var legacy = NightPrice(unit.PriceRule, d, dayPrices);
                if (legacy is null)
                {
                    quote.Error = "A választott időszak egy részére nincs meghirdetett ár — nem foglalható.";
                    return quote;
                }
                price = legacy.Value;
                label = KindLabel(KindOf(d));
            }

            if (unit.PriceMode == PriceMode.PerPerson) price *= guests;
            buckets[(label, price)] = buckets.TryGetValue((label, price), out var c) ? c + 1 : 1;
        }

        foreach (var ((label, price), count) in buckets.OrderByDescending(x => x.Value))
            quote.Lines.Add(new QuoteLine(label, count, price));
        quote.AccommodationTotal = quote.Lines.Sum(l => l.Total);
        quote.TotalGuests = adults + children + freeChildren;

        // --- Idegenforgalmi adó: a mentességi korhatár miatt a gyerekeket nem számoljuk. ---
        if (tax is not null && tax.IsActive)
        {
            var taxable = Math.Max(0, adults);
            quote.TaxableGuests = taxable;
            if (tax.Mode == TouristTaxMode.PerPersonPerNight)
            {
                var taxedNights = 0;
                for (var d = start; d < end; d = d.AddDays(1))
                    if (tax.AppliesOn(d)) taxedNights++;
                quote.TouristTaxAmount = tax.Amount * taxable * taxedNights;
            }
            else
            {
                var covered = tax.AppliesOn(start) || tax.AppliesOn(end.AddDays(-1));
                if (covered)
                    quote.TouristTaxAmount = Math.Round(quote.AccommodationTotal * tax.Amount / 100m, 0);
            }
        }

        return quote;
    }

    /// <summary>A szoba szálláshelyének aktív időszakos árszabályai (ha be vannak töltve).</summary>
    public static IReadOnlyList<RatePlan> PlansOf(Apartment a) =>
        a.Property?.RatePlans is { Count: > 0 } plans
            ? plans.Where(p => p.IsActive).ToList()
            : Array.Empty<RatePlan>();

    /// <summary>
    /// Egy éjszaka ára egy egységre: napi egyedi ár → időszakos árszabály →
    /// (örökölt) hónap-alapú árszabály. null = nincs ár, a nap nem foglalható.
    /// </summary>
    public static decimal? UnitNightPrice(Apartment a, DateOnly night, IReadOnlyDictionary<DateOnly, decimal>? dayPrices = null)
    {
        if (dayPrices is not null && dayPrices.TryGetValue(night, out var custom))
            return custom;

        var plans = PlansOf(a);
        if (plans.Count > 0)
        {
            var plan = PlanFor(plans, a.Id, night);
            return plan is null ? null : PlanNightPrice(plan, night);
        }

        return NightPrice(a.PriceRule, night);
    }

    // ---------- Árazás ----------

    /// <summary>
    /// Egy adott időszak napi egyedi árai (naptárból beállított felülbírálások).
    /// A vég exkluzív, mint a foglalásoknál.
    /// </summary>
    public async Task<Dictionary<DateOnly, decimal>> DayPricesAsync(int apartmentId, DateOnly start, DateOnly end) =>
        await _db.DayPrices
            .Where(p => p.ApartmentId == apartmentId && p.Date >= start && p.Date < end)
            .ToDictionaryAsync(p => p.Date, p => p.Price);

    /// <summary>
    /// Egy éjszaka ára: a napi egyedi ár (ha van) felülírja a szabályt.
    /// null, ha sem egyedi ár, sem lefedő szabály nincs a napra
    /// (ilyenkor az apartman arra a napra nem foglalható árral).
    /// </summary>
    public static decimal? NightPrice(PriceRule? rule, DateOnly night, IReadOnlyDictionary<DateOnly, decimal>? dayPrices = null)
    {
        if (dayPrices is not null && dayPrices.TryGetValue(night, out var custom))
            return custom;

        if (rule is null) return null;

        // A szűkebb hónap-tartomány erősebb: így az "egész éves" alapár mellett
        // a nyári/szezonális tétel érvényesül a saját hónapjaiban.
        foreach (var item in rule.Items.OrderBy(i => RangeWidth(i.MonthFrom, i.MonthTo)))
        {
            if (!MonthInRange(night.Month, item.MonthFrom, item.MonthTo)) continue;

            // Ünnepnap (± kiterjesztés) a legerősebb, ha van rá ár.
            if (item.HolidayPrice.HasValue && HungarianHolidays.IsHolidayOrNear(night, item.HolidayExtendDays))
                return item.HolidayPrice;

            if (item.FixedPrice.HasValue) return item.FixedPrice;

            // Hétvégi éjszaka: szombat és vasárnap.
            var weekend = night.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            if (weekend && item.WeekendPrice.HasValue) return item.WeekendPrice;

            return item.WeekdayPrice ?? item.WeekendPrice;
        }

        return null;
    }

    /// <summary>
    /// A tartózkodás teljes ára (éjszakánként összegezve). null, ha bármelyik
    /// éjszakára nincs ár. Fő/éj módban a létszámmal szorzunk.
    /// </summary>
    public static decimal? StayPrice(Apartment apartment, DateOnly start, DateOnly end, int guests,
        IReadOnlyDictionary<DateOnly, decimal>? dayPrices = null, decimal priceDeltaPerNight = 0)
    {
        if (end <= start) return null;

        decimal total = 0;
        for (var d = start; d < end; d = d.AddDays(1))
        {
            var night = UnitNightPrice(apartment, d, dayPrices);
            if (night is null) return null;
            total += night.Value + priceDeltaPerNight;
        }

        return apartment.PriceMode == PriceMode.PerPerson ? total * Math.Max(1, guests) : total;
    }

    /// <summary>Az egyetlen ajánlat teljes ára a saját havi és férőhely-árazásával.</summary>
    public static decimal? OfferStayPrice(Apartment apartment, RoomOffer offer, DateOnly start, DateOnly end,
        int guests, IReadOnlyDictionary<DateOnly, decimal>? dayPrices = null)
    {
        if (end <= start) return null;
        var total = 0m;
        var guestCount = Math.Max(1, guests);

        for (var d = start; d < end; d = d.AddDays(1))
        {
            decimal? night;
            if (dayPrices is not null && dayPrices.TryGetValue(d, out var overridePrice))
                night = overridePrice;
            else if (offer.Rates.Any())
                night = OfferNightPrice(offer.Rates, d);
            else
                night = UnitNightPrice(apartment, d, dayPrices);

            if (night is null) return null;
            var multiplier = offer.PriceMode == PriceMode.PerPerson
                ? GuestPriceMultiplier(offer, guestCount)
                : 1m;
            var nightlyTotal = night.Value * multiplier;
            if (offer.MinimumRoomPricePerNight is decimal minimum)
                nightlyTotal = Math.Max(nightlyTotal, minimum);
            total += nightlyTotal;
        }

        return total;
    }

    public static decimal? OfferNightPrice(IEnumerable<RoomOfferRate> rates, DateOnly night)
    {
        foreach (var item in rates.OrderBy(i => RangeWidth(i.MonthFrom, i.MonthTo)))
        {
            if (!MonthInRange(night.Month, item.MonthFrom, item.MonthTo)) continue;
            if (item.HolidayPrice.HasValue && HungarianHolidays.IsHolidayOrNear(night, item.HolidayExtendDays))
                return item.HolidayPrice;
            if (item.FixedPrice.HasValue) return item.FixedPrice;
            if (night.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                return item.WeekendPrice ?? item.WeekdayPrice;
            return item.WeekdayPrice ?? item.WeekendPrice;
        }

        return null;
    }

    private static decimal GuestPriceMultiplier(RoomOffer offer, int guests)
    {
        var total = 0m;
        for (var guest = 1; guest <= guests; guest++)
        {
            var discount = offer.OccupancyDiscounts
                .Where(d => d.GuestNumber == guest)
                .Select(d => d.DiscountPercent)
                .FirstOrDefault();
            total += 1m - Math.Clamp(discount, 0, 100) / 100m;
        }

        return total;
    }

    // ---------- Kiadhatóság (naptár-szabály) ----------

    /// <summary>Egy éjszaka a szabály szerint kiadható-e (hónap-tartomány, csak hétvége).</summary>
    public static bool NightOpen(AvailabilityRule? rule, DateOnly night)
    {
        if (rule is null) return true;

        if (!rule.OpenAllYear && !MonthInRange(night.Month, rule.MonthFrom, rule.MonthTo))
            return false;

        if (rule.WeekendsOnly && night.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            return false;

        return true;
    }

    /// <summary>A teljes tartózkodás szabály-ellenőrzése. null = rendben; egyébként a hibaüzenet.</summary>
    public async Task<string?> ValidateStayAsync(Apartment apartment, DateOnly start, DateOnly end, int? ignoreBookingId = null)
    {
        if (end <= start) return "A távozás napja az érkezés után kell legyen.";

        var nights = end.DayNumber - start.DayNumber;

        // Időszakos árszabályok: lefedettség + min/max éj + előfoglalási idő.
        var plans = PlansOf(apartment);
        if (plans.Count > 0)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            for (var d = start; d < end; d = d.AddDays(1))
            {
                var plan = PlanFor(plans, apartment.Id, d);
                if (plan is null)
                    return "A választott időszak egy részére nincs meghirdetett ár — nem foglalható.";
                if (nights < plan.MinNights)
                {
                    // Kivétel: ha a foglalások közé szorult szabad rés úgyis rövidebb a
                    // minimumnál, ne maradjon kihasználatlanul — engedjük a rés lefoglalását.
                    var gapExempt = plan.AllowGapFill
                        && await GapNightsAsync(apartment, start, end, plan.MinNights, ignoreBookingId) < plan.MinNights;
                    if (!gapExempt) return $"Erre az időszakra minimum {plan.MinNights} éjszaka foglalható.";
                }
                if (plan.MaxNights is int maxN && nights > maxN) return $"Erre az időszakra maximum {maxN} éjszaka foglalható.";
                if (start.DayNumber - today.DayNumber < plan.MinLeadDays)
                    return $"Ez az időszak legkésőbb az érkezés előtt {plan.MinLeadDays} nappal foglalható.";
                if (plan.MaxLeadDays is int maxLead && d.DayNumber - today.DayNumber > maxLead)
                    return $"Ez az időszak legfeljebb {maxLead} nappal előre foglalható.";
            }
        }

        var rule = apartment.AvailabilityRule;
        if (rule is not null)
        {
            if (nights < rule.MinNights) return $"Minimum {rule.MinNights} éjszaka foglalható.";
            if (nights > rule.MaxNights) return $"Maximum {rule.MaxNights} éjszaka foglalható.";
        }

        for (var d = start; d < end; d = d.AddDays(1))
        {
            if (!NightOpen(rule, d))
                return "A választott időszak egy része nem kiadható időszakra esik.";
        }

        return null;
    }

    /// <summary>
    /// A [start,end) foglalást körülvevő szabad rés hossza éjszakában — meddig tart a
    /// szabad időszak visszafelé és előre, amíg foglalás/zárolás vagy nem-kiadható nap
    /// nem határolja. Csak addig keres, amíg a rés el nem éri a minNights-et (azon túl
    /// már úgyis teljesül a minimum, a pontos hossz nem számít).
    /// </summary>
    private async Task<int> GapNightsAsync(Apartment apartment, DateOnly start, DateOnly end, int minNights, int? ignoreBookingId)
    {
        var rule = apartment.AvailabilityRule;
        var unitCount = Math.Max(1, apartment.UnitCount);
        var windowStart = start.AddDays(-minNights);
        var windowEnd = end.AddDays(minNights);

        var blocked = await _db.CalendarBlocks.AsNoTracking()
            .Where(x => x.ApartmentId == apartment.Id && x.StartDate < windowEnd && windowStart < x.EndDate)
            .Select(x => new { x.StartDate, x.EndDate, x.Units })
            .ToListAsync();

        var bookings = await _db.Bookings.AsNoTracking()
            .Where(b => b.ApartmentId == apartment.Id
                        && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed)
                        && b.StartDate < windowEnd && windowStart < b.EndDate
                        && (ignoreBookingId == null || b.Id != ignoreBookingId))
            .Select(b => new { b.StartDate, b.EndDate, b.Units })
            .ToListAsync();

        // A zárolás lehet részleges is: a külső naptárból (iCal) importált foglalás EGY
        // egységet zár a készletből (Units = 1), a kézi zárolás az egészet (Units = 0).
        bool DayFree(DateOnly d)
        {
            if (!NightOpen(rule, d)) return false;

            var covering = blocked.Where(x => x.StartDate <= d && d < x.EndDate).ToList();
            if (covering.Any(x => x.Units <= 0)) return false;

            var taken = covering.Sum(x => x.Units)
                        + bookings.Where(b => b.StartDate <= d && d < b.EndDate).Sum(b => Math.Max(1, b.Units));
            return taken < unitCount;
        }

        var gapStart = start;
        while (gapStart > windowStart && DayFree(gapStart.AddDays(-1)))
            gapStart = gapStart.AddDays(-1);

        var gapEnd = end;
        while (gapEnd < windowEnd && DayFree(gapEnd))
            gapEnd = gapEnd.AddDays(1);

        return gapEnd.DayNumber - gapStart.DayNumber;
    }

    // ---------- Ütközés (foglalások + zárolások) ----------

    /// <summary>
    /// Foglalt-e az apartman a [start, end) időszak bármely éjszakáján.
    /// A jóváhagyás alatt lévő (Pending) foglalás is foglaltnak számít a vendégek felé.
    /// </summary>
    public async Task<bool> HasConflictAsync(int apartmentId, DateOnly start, DateOnly end, int? ignoreBookingId = null)
    {
        var bookingConflict = await _db.Bookings.AnyAsync(b =>
            b.ApartmentId == apartmentId
            && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed)
            && b.StartDate < end && start < b.EndDate
            && (ignoreBookingId == null || b.Id != ignoreBookingId));
        if (bookingConflict) return true;

        // Zárolás: a teljes készletet lezáró (Units = 0, kézi) mindig ütközés. A részleges
        // (külső naptárból jött) zárolás csak akkor, ha elfogyott tőle a készlet — ezt az
        // AvailableUnitsAsync számolja ki, mert csak az ismeri a szobatípus darabszámát.
        if (await _db.CalendarBlocks.AnyAsync(x =>
                x.ApartmentId == apartmentId && x.Units <= 0 && x.StartDate < end && start < x.EndDate))
            return true;

        var apartment = await _db.Apartments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == apartmentId);
        if (apartment is null) return false;

        return await AvailableUnitsAsync(apartment, start, end, ignoreBookingId) <= 0;
    }

    /// <summary>
    /// Hány szoba foglalható még ebből a típusból a [start, end) időszakra.
    /// A készletből (UnitCount) levonjuk az átfedő foglalások darabszámát
    /// (a legfoglaltabb éjszaka számít); kézi zárolás a teljes készletet lezárja.
    /// </summary>
    public async Task<int> AvailableUnitsAsync(Apartment apartment, DateOnly start, DateOnly end, int? ignoreBookingId = null)
    {
        var unitCount = Math.Max(1, apartment.UnitCount);

        var blocks = await _db.CalendarBlocks.AsNoTracking()
            .Where(x => x.ApartmentId == apartment.Id && x.StartDate < end && start < x.EndDate)
            .Select(x => new { x.StartDate, x.EndDate, x.Units })
            .ToListAsync();

        // Kézi zárolás (Units = 0) a teljes készletet lezárja.
        if (blocks.Any(x => x.Units <= 0)) return 0;

        var overlapping = await _db.Bookings.AsNoTracking()
            .Where(b => b.ApartmentId == apartment.Id
                        && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed)
                        && b.StartDate < end && start < b.EndDate
                        && (ignoreBookingId == null || b.Id != ignoreBookingId))
            .Select(b => new { b.StartDate, b.EndDate, b.Units })
            .ToListAsync();

        var maxBooked = 0;
        for (var d = start; d < end; d = d.AddDays(1))
        {
            var booked = overlapping.Where(b => b.StartDate <= d && d < b.EndDate).Sum(b => Math.Max(1, b.Units))
                         + blocks.Where(x => x.StartDate <= d && d < x.EndDate).Sum(x => x.Units);
            if (booked > maxBooked) maxBooked = booked;
        }

        return Math.Max(0, unitCount - maxBooked);
    }

    /// <summary>
    /// Azok a napok a [start, end) tartományból, amikorra egy szabad egység sincs a
    /// szobatípusból — akár mert kézi zárolás fedi, akár mert a foglalások (jóváhagyás
    /// alatt lévők is!) betöltik a teljes készletet. Ezekre a napokra a vendégoldali
    /// dátumválasztó nem ad árat, így nem is választhatók ki.
    /// </summary>
    public async Task<HashSet<DateOnly>> FullyBookedDaysAsync(Apartment apartment, DateOnly start, DateOnly end)
    {
        var unitCount = Math.Max(1, apartment.UnitCount);

        var blocks = await _db.CalendarBlocks.AsNoTracking()
            .Where(x => x.ApartmentId == apartment.Id && x.StartDate < end && start < x.EndDate)
            .Select(x => new { x.StartDate, x.EndDate, x.Units })
            .ToListAsync();

        var bookings = await _db.Bookings.AsNoTracking()
            .Where(b => b.ApartmentId == apartment.Id
                        && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed)
                        && b.StartDate < end && start < b.EndDate)
            .Select(b => new { b.StartDate, b.EndDate, b.Units })
            .ToListAsync();

        var result = new HashSet<DateOnly>();
        for (var d = start; d < end; d = d.AddDays(1))
        {
            var covering = blocks.Where(x => x.StartDate <= d && d < x.EndDate).ToList();
            if (covering.Any(x => x.Units <= 0)) { result.Add(d); continue; }

            var booked = bookings.Where(b => b.StartDate <= d && d < b.EndDate).Sum(b => Math.Max(1, b.Units))
                         + covering.Sum(x => x.Units);
            if (booked >= unitCount) result.Add(d);
        }
        return result;
    }

    /// <summary>Effektív takarítási hossz percben (egység-felülbírálás → szálláshely → 120).</summary>
    public static int EffectiveCleaningMinutes(Apartment a) =>
        a.CleaningMinutesOverride ?? a.Property?.CleaningMinutes ?? 120;

    // A check-in / check-out sorrendje: egység-felülbírálás → szálláshely (a varázsló
    // „Check-in / Check-out" lépése) → naptár-szabály → alapérték. A szálláshely azért
    // előzi a szabályt, mert a szabály a szoba-űrlap mentésekor magától létrejön, és ha
    // ott nincs kitöltve az idő, 14:00/10:00-t kap — az elnyomná a varázslóban megadott
    // értéket. A takarítás idősávja is ehhez a két időponthoz igazodik.
    public static TimeOnly EffectiveCheckIn(Apartment a) =>
        a.CheckInTimeOverride ?? a.Property?.CheckInFrom ?? a.AvailabilityRule?.CheckInTime ?? new TimeOnly(14, 0);

    public static TimeOnly EffectiveCheckOut(Apartment a) =>
        a.CheckOutTimeOverride ?? a.Property?.CheckOutTo ?? a.AvailabilityRule?.CheckOutTime ?? new TimeOnly(10, 0);

    /// <summary>Takarítási időzítés — a szálláshely varázslójának takarítás lépéséből.</summary>
    public static CleaningTiming EffectiveCleaningTiming(Apartment a) =>
        a.Property?.CleaningTiming ?? CleaningTiming.BeforeCheckIn;

    /// <summary>Eltolás percben a check-in / check-out időponttól.</summary>
    public static int EffectiveCleaningOffset(Apartment a) =>
        a.Property?.CleaningOffsetMinutes ?? 0;

    /// <summary>
    /// Egy jóváhagyott foglaláshoz tartozó takarítási idősáv (helyi idő). A hosszt, az
    /// időzítést és az eltolást a FOGLALÁS pillanatképe adja (jóváhagyáskor rögzítjük), a
    /// check-in / check-out időpont viszont az egység aktuális beállítása — ez utóbbi az,
    /// amit a vendég és a takarító is a helyszínen tapasztal.
    ///
    /// Érkezés előtti takarítás: az eltolással a check-in ELŐTT ér véget, és onnan visszafelé
    /// tart a takarítás hosszáig. Távozás utáni: az eltolással a check-out UTÁN kezdődik.
    /// </summary>
    public static (DateTime Start, DateTime End) CleaningWindow(Booking booking, Apartment apartment)
    {
        var minutes = Math.Max(0, booking.CleaningMinutes);
        var offset = Math.Max(0, booking.CleaningOffsetMinutes);

        if (booking.CleaningTiming == CleaningTiming.AfterCheckOut)
        {
            var start = booking.EndDate.ToDateTime(EffectiveCheckOut(apartment)).AddMinutes(offset);
            return (start, start.AddMinutes(minutes));
        }

        var end = booking.StartDate.ToDateTime(EffectiveCheckIn(apartment)).AddMinutes(-offset);
        return (end.AddMinutes(-minutes), end);
    }

    private static bool MonthInRange(int month, int from, int to) =>
        from <= to ? month >= from && month <= to
                   : month >= from || month <= to; // átfordulós tartomány (pl. 11 → 2)

    /// <summary>A hónap-tartomány szélessége (átfordulóst is kezelve) — a szűkebb erősebb.</summary>
    private static int RangeWidth(int from, int to) =>
        from <= to ? to - from : 12 - from + to;
}
