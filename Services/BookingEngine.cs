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
    /// A napra és létszámra vonatkozó árszabály kiválasztása: az egység-specifikus szabály
    /// erősebb a szálláshely-szintűnél; azonos szinten a rövidebb (szűkebb) dátum-tartomány
    /// nyer; azonos szűkösségnél a magasabb (szigorúbb) ár érvényesül. Egy szabály csak akkor
    /// jön szóba, ha a napot lefedi, a bejelölt naptípusai közé tartozik, a létszám a
    /// Min/MaxOccupancy tartományába esik, ÉS van ára arra a létszámra.
    /// null, ha a napot/létszámot semmilyen szabály nem árazza — ilyenkor nem foglalható.
    /// </summary>
    public static RatePlan? PlanFor(IEnumerable<RatePlan> plans, int apartmentId, DateOnly night, int guests)
    {
        RatePlan? best = null;
        var overridden = HasDayOverride(plans, apartmentId, night);
        foreach (var plan in plans)
        {
            if (!plan.AppliesTo(night)) continue;
            if (plan.ApartmentId is not null && plan.ApartmentId != apartmentId) continue;
            if (overridden && !plan.IsDayOverride) continue;
            if (guests < plan.MinOccupancy || guests > plan.MaxOccupancy) continue;
            if (plan.PriceFor(guests) is null) continue;
            if (best is null) { best = plan; continue; }

            var bestSpecific = best.ApartmentId is not null;
            var planSpecific = plan.ApartmentId is not null;
            if (planSpecific != bestSpecific)
            {
                if (planSpecific) best = plan;
                continue;
            }
            if (plan.RangeDays < best.RangeDays) best = plan;
            else if (plan.RangeDays == best.RangeDays
                     && plan.PriceFor(guests) > best.PriceFor(guests)) best = plan;
        }
        return best;
    }

    /// <summary>
    /// Van-e az éjszakára naptárból megadott napi felülírás (<see cref="RatePlan.IsDayOverride"/>)
    /// az egységre — ha igen, a normál árszabályok arra az éjszakára nem számítanak.
    /// </summary>
    public static bool HasDayOverride(IEnumerable<RatePlan> plans, int apartmentId, DateOnly night) =>
        plans.Any(p => p.IsDayOverride && p.ApartmentId == apartmentId && p.AppliesTo(night));

    /// <summary>Egy szálláshely (és egység) összes szabálya — a hívó tölti be egyszer.</summary>
    public async Task<List<RatePlan>> RatePlansAsync(int propertyId) =>
        await _db.RatePlans.AsNoTracking()
            .Include(p => p.OccupancyPrices)
            .Where(p => p.PropertyId == propertyId)
            .ToListAsync();

    /// <summary>
    /// Tételes árkalkuláció egy tartózkodásra az időszakos árszabályokból:
    /// napi árak ártípus szerint csoportosítva, IFA külön soron, végösszeg.
    /// Ha nincsenek szabályok, a régi (hónap-alapú) árazásra esik vissza.
    /// A freeChildren (a szálláshely FreeChildAgeLimit-je alatti gyermekek száma) díjmentes —
    /// a fő/éj szorzóba nem számít bele, csak a vendéglétszám megjelenítésénél/kapacitásnál.
    /// </summary>
    /// <param name="isGapFillStay">Igaz, ha a foglalás csak a "rövidebb foglalás engedélyezése"
    /// kivétellel (a foglalások közé szorult, minimumnál rövidebb rés kitöltése) jött létre — ezt
    /// a hívó dönti el előre (ld. <see cref="IsGapFillEligibleAsync"/>), mert ehhez a foglalás
    /// környezetét (szomszédos foglalások/zárolások) kell ismerni, amit ez a statikus metódus
    /// nem ér el. Ilyenkor a MinNights korlát nem érvényesül, de a szabály soronkénti
    /// felár-százaléka (<see cref="RatePlanOccupancyPrice.GapFillSurchargePercent"/>) igen.</param>
    public static StayQuote QuoteStay(Apartment unit, IReadOnlyList<RatePlan> plans, TouristTax? tax,
        DateOnly start, DateOnly end, int adults, int children, int freeChildren = 0,
        IReadOnlyDictionary<DateOnly, decimal>? dayPrices = null, DateOnly? bookedOn = null,
        bool isGapFillStay = false)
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
            // A régi (örökölt) árazásnál a szoba PriceMode-ja szerint kell a fő-vel szorozni;
            // az új, létszám szerinti RatePlan-áraknál a létszám már benne van a kiválasztott
            // ár összegében, azt nem szabad tovább szorozni.
            var applyPriceModeMultiplier = true;

            if (dayPrices is not null && dayPrices.TryGetValue(d, out var custom))
            {
                price = custom;
                label = "egyedi napi ár";
            }
            else if (hasPlans)
            {
                var plan = PlanFor(plans, unit.Id, d, guests);
                if (plan is null)
                {
                    quote.Error = "A választott időszak/létszám egy részére nincs meghirdetett ár — nem foglalható.";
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
                var usesGapFill = false;
                if (nights < plan.MinNights)
                {
                    if (!(isGapFillStay && plan.AllowGapFill))
                    {
                        quote.Error = $"Erre az időszakra minimum {plan.MinNights} éjszaka foglalható.";
                        return quote;
                    }
                    usesGapFill = true;
                }
                if (plan.MaxNights is int maxN && nights > maxN)
                {
                    quote.Error = $"Erre az időszakra maximum {maxN} éjszaka foglalható.";
                    return quote;
                }

                price = (usesGapFill ? plan.GapFillPriceFor(guests) : plan.PriceFor(guests))!.Value;
                label = usesGapFill ? KindLabel(KindOf(d)) + " (rövidebb foglalás felárral)" : KindLabel(KindOf(d));
                applyPriceModeMultiplier = false;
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

            if (applyPriceModeMultiplier && unit.PriceMode == PriceMode.PerPerson) price *= guests;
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

    /// <summary>A szoba szálláshelyének időszakos árszabályai (ha be vannak töltve).</summary>
    public static IReadOnlyList<RatePlan> PlansOf(Apartment a) =>
        a.Property?.RatePlans is { Count: > 0 } plans
            ? plans.ToList()
            : Array.Empty<RatePlan>();

    /// <summary>
    /// Egy éjszaka "-tól" ára egy egységre, létszámtól függetlenül (pl. a naptár napi cellájához):
    /// napi egyedi ár → az adott napra érvényes szabályok legolcsóbb megadott létszám-ára →
    /// (örökölt) hónap-alapú árszabály. null = nincs ár, a nap nem foglalható.
    /// </summary>
    public static decimal? UnitNightPrice(Apartment a, DateOnly night, IReadOnlyDictionary<DateOnly, decimal>? dayPrices = null)
    {
        if (dayPrices is not null && dayPrices.TryGetValue(night, out var custom))
            return custom;

        var plans = PlansOf(a);
        if (plans.Count > 0)
        {
            decimal? min = null;
            var overridden = HasDayOverride(plans, a.Id, night);
            foreach (var plan in plans)
            {
                if (!plan.AppliesTo(night)) continue;
                if (plan.ApartmentId is not null && plan.ApartmentId != a.Id) continue;
                if (overridden && !plan.IsDayOverride) continue;
                foreach (var op in plan.OccupancyPrices)
                    if (min is null || op.Price < min) min = op.Price;
            }
            return min;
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
    /// éjszakára nincs ár. Létszám szerinti árszabályoknál (RatePlan) az adott létszámhoz
    /// megadott éjszakai ár számít — ha arra a létszámra nincs kitöltött ár, null. Örökölt
    /// árazásnál fő/éj módban a létszámmal szorzunk.
    /// </summary>
    public static decimal? StayPrice(Apartment apartment, DateOnly start, DateOnly end, int guests,
        IReadOnlyDictionary<DateOnly, decimal>? dayPrices = null, decimal priceDeltaPerNight = 0)
    {
        if (end <= start) return null;

        decimal total = 0;
        var plans = PlansOf(apartment);
        if (plans.Count > 0)
        {
            var g = Math.Max(1, guests);
            for (var d = start; d < end; d = d.AddDays(1))
            {
                decimal night;
                if (dayPrices is not null && dayPrices.TryGetValue(d, out var custom))
                    night = apartment.PriceMode == PriceMode.PerPerson ? custom * g : custom;
                else if (PlanFor(plans, apartment.Id, d, g)?.PriceFor(g) is decimal planPrice)
                    night = planPrice;
                else
                    return null;
                total += night + priceDeltaPerNight;
            }
            return total;
        }

        for (var d = start; d < end; d = d.AddDays(1))
        {
            var night = UnitNightPrice(apartment, d, dayPrices);
            if (night is null) return null;
            total += night.Value + priceDeltaPerNight;
        }

        return apartment.PriceMode == PriceMode.PerPerson ? total * Math.Max(1, guests) : total;
    }

    /// <summary>
    /// Mely létszámokra foglalható az egység a partner által kitöltött árak alapján.
    /// Dátummal: az a létszám jó, amelyre a tartózkodás MINDEN éjszakájára van árszabály
    /// kitöltött árral. Dátum nélkül: amelyre bármely még érvényes, az egységre vonatkozó
    /// szabályban van ár. Árszabály nélkül (örökölt árazás) 1..férőhely. A férőhely
    /// (MaxGuests) mindig felső korlát, ha meg van adva. Növekvő sorrendben.
    /// </summary>
    public static List<int> PricedGuestCounts(Apartment apartment, DateOnly? start, DateOnly? end, DateOnly? today = null)
    {
        var plans = PlansOf(apartment);
        var cap = apartment.MaxGuests > 0 ? apartment.MaxGuests : 0;
        if (plans.Count == 0)
            return Enumerable.Range(1, Math.Max(1, cap)).ToList();

        var relevant = plans.Where(p => p.ApartmentId is null || p.ApartmentId == apartment.Id).ToList();
        var candidates = relevant
            .SelectMany(p => p.OccupancyPrices
                .Where(op => op.GuestCount >= p.MinOccupancy && op.GuestCount <= p.MaxOccupancy)
                .Select(op => op.GuestCount))
            .Where(g => g >= 1 && (cap == 0 || g <= cap))
            .Distinct()
            .OrderBy(g => g)
            .ToList();

        if (start is DateOnly s && end is DateOnly e && e > s)
        {
            return candidates.Where(g =>
            {
                for (var d = s; d < e; d = d.AddDays(1))
                    if (PlanFor(relevant, apartment.Id, d, g) is null) return false;
                return true;
            }).ToList();
        }

        var now = today ?? DateOnly.FromDateTime(DateTime.Today);
        return candidates.Where(g => relevant.Any(p => !p.IsExpired(now)
            && g >= p.MinOccupancy && g <= p.MaxOccupancy && p.PriceFor(g) is not null)).ToList();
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

    /// <summary>A teljes tartózkodás szabály-ellenőrzése. null = rendben; egyébként a hibaüzenet.
    /// A guests paraméter adja meg, mely árszabály jön szóba (létszám szerinti árazásnál
    /// kötelező) — null esetén a napra eső bármelyik (létszámtól független) szabály elég.</summary>
    public async Task<string?> ValidateStayAsync(Apartment apartment, DateOnly start, DateOnly end, int guests, int? ignoreBookingId = null)
    {
        if (end <= start) return "A távozás napja az érkezés után kell legyen.";

        var nights = end.DayNumber - start.DayNumber;

        // Időszakos árszabályok: lefedettség + létszám + min/max éj + előfoglalási idő.
        var plans = PlansOf(apartment);
        if (plans.Count > 0)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            for (var d = start; d < end; d = d.AddDays(1))
            {
                var plan = PlanFor(plans, apartment.Id, d, guests);
                if (plan is null)
                    return "A választott időszak/létszám egy részére nincs meghirdetett ár — nem foglalható.";
                if (nights < plan.MinNights)
                {
                    // Kivétel: ha a foglalások közé szorult szabad rés úgyis rövidebb a
                    // minimumnál, ne maradjon kihasználatlanul — engedjük a rés lefoglalását
                    // (a QuoteStay-nek ilyenkor a felár-százalékkal kell majd áraznia).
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
    /// Igaz, ha a [start,end) tartózkodás valamelyik szabály MinNights-jánál rövidebb, és CSAK
    /// azért foglalható, mert a "rövidebb foglalás engedélyezése" kivétel egy foglalások közé
    /// szorult, úgyis kihasználatlan rést tölt ki. Ezt kell átadni a <see cref="QuoteStay"/>
    /// isGapFillStay paraméterének, hogy a szabály soronkénti felár-százaléka érvényesüljön.
    /// </summary>
    public async Task<bool> IsGapFillEligibleAsync(Apartment apartment, DateOnly start, DateOnly end, int guests, int? ignoreBookingId = null)
    {
        if (end <= start) return false;
        var nights = end.DayNumber - start.DayNumber;

        var plans = PlansOf(apartment);
        foreach (var plan in plans)
        {
            if (!plan.AllowGapFill || nights >= plan.MinNights) continue;
            if (plan.ApartmentId is not null && plan.ApartmentId != apartment.Id) continue;
            if (guests < plan.MinOccupancy || guests > plan.MaxOccupancy) continue;

            var coversWholeStay = true;
            for (var d = start; d < end; d = d.AddDays(1))
            {
                // Napi felülírással elfedett éjszakán a normál szabály nem érvényes.
                if (plan.AppliesTo(d) && (plan.IsDayOverride || !HasDayOverride(plans, apartment.Id, d))) continue;
                coversWholeStay = false;
                break;
            }
            if (!coversWholeStay) continue;

            if (await GapNightsAsync(apartment, start, end, plan.MinNights, ignoreBookingId) < plan.MinNights)
                return true;
        }
        return false;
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
                        && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed
                            || (b.Status == BookingStatus.AwaitingPayment && b.HoldExpiresAtUtc > DateTime.UtcNow))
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
            && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed
                || (b.Status == BookingStatus.AwaitingPayment && b.HoldExpiresAtUtc > DateTime.UtcNow))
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
                        && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed
                            || (b.Status == BookingStatus.AwaitingPayment && b.HoldExpiresAtUtc > DateTime.UtcNow))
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
                        && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed
                            || (b.Status == BookingStatus.AwaitingPayment && b.HoldExpiresAtUtc > DateTime.UtcNow))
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
