using System.ComponentModel.DataAnnotations;
using foglalas.Services;

namespace foglalas.Models;

/// <summary>Mely naptípusokra érvényes egy árszabály — több is bejelölhető (flags).</summary>
[Flags]
public enum RuleDays
{
    None = 0,
    Monday = 1,
    Tuesday = 2,
    Wednesday = 4,
    Thursday = 8,
    Friday = 16,
    Saturday = 32,
    Sunday = 64,
    PreHoliday = 128,
    Holiday = 256,
    PostHoliday = 512,
    AllWeek = Monday | Tuesday | Wednesday | Thursday | Friday | Saturday | Sunday,
    All = AllWeek | PreHoliday | Holiday | PostHoliday
}

/// <summary>
/// Naptáras időszakhoz kötött árszabály — a rugalmas árkezelés magja. Egy szálláshelyhez
/// (vagy azon belül egy konkrét foglalható egységhez) korlátlan számú szabály vehető fel,
/// mindegyik egy konkrét dátumtól dátumig szól (nem ismétlődik évente — lejárat után a
/// partner új szabályt vesz fel a következő időszakra), és csak a bejelölt naptípusokra
/// (<see cref="Days"/>) érvényes. Az ár létszám szerint van megadva: <see cref="MinOccupancy"/>
/// és <see cref="MaxOccupancy"/> közötti minden létszámhoz külön teljes éjszakai ár tartozik
/// (<see cref="OccupancyPrices"/>) — nincs automatikus fő-szorzás. A napi ár a napra illeszkedő
/// LEGRÖVIDEBB (legszűkebb) szabályból számítódik, azonos szűkösségnél a magasabb ár nyer.
/// Az árszabályok egyben a foglalhatóságot is jelentik: ha egy éjszakát/létszámot semelyik
/// szabály nem áraz, arra nem indítható foglalás.
/// </summary>
public class RatePlan
{
    public int Id { get; set; }

    public int PropertyId { get; set; }
    public Property? Property { get; set; }

    /// <summary>Ha meg van adva, a szabály csak erre az egységre (szobára) érvényes;
    /// null = a szálláshely minden egységére.</summary>
    public int? ApartmentId { get; set; }
    public Apartment? Apartment { get; set; }

    /// <summary>A szabály első érvényes napja (befoglaló).</summary>
    public DateOnly StartDate { get; set; }

    /// <summary>A szabály utolsó érvényes napja (befoglaló).</summary>
    public DateOnly EndDate { get; set; }

    /// <summary>Mely napokra (és ünnep ±1 napra) vonatkozik ez a szabály.</summary>
    public RuleDays Days { get; set; } = RuleDays.All;

    [Range(1, 365)]
    public int MinNights { get; set; } = 1;

    /// <summary>
    /// Kivétel a minimum éjszaka szabály alól: ha egy foglalások (vagy nem kiadható napok)
    /// közé szorult szabad rés rövidebb, mint MinNights — tehát ide úgysem férne be egy
    /// szabályos hosszúságú foglalás —, akkor a rés is lefoglalható a minimum alatt, nehogy
    /// üresen maradjon.
    /// </summary>
    public bool AllowGapFill { get; set; }

    /// <summary>Maximum foglalható éjszakák száma (opcionális).</summary>
    [Range(1, 365)]
    public int? MaxNights { get; set; }

    /// <summary>Legalább ennyi nappal az érkezés előtt kell foglalni (0 = akár aznap).</summary>
    [Range(0, 365)]
    public int MinLeadDays { get; set; }

    /// <summary>Legfeljebb ennyi nappal előre lehet foglalni (opcionális).</summary>
    [Range(1, 730)]
    public int? MaxLeadDays { get; set; }

    /// <summary>A szabály által árazott létszám alsó határa (befoglaló).</summary>
    [Range(1, 100)]
    public int MinOccupancy { get; set; } = 1;

    /// <summary>A szabály által árazott létszám felső határa (befoglaló).</summary>
    [Range(1, 100)]
    public int MaxOccupancy { get; set; } = 1;

    /// <summary>A <see cref="MinOccupancy"/>–<see cref="MaxOccupancy"/> tartomány létszámaihoz
    /// tartozó teljes éjszakai árak — csak azokra a létszámokra foglalható, amelyekhez van sor.</summary>
    public ICollection<RatePlanOccupancyPrice> OccupancyPrices { get; set; } = new List<RatePlanOccupancyPrice>();

    /// <summary>
    /// Naptárból, tömeges árszerkesztéssel megadott napi felülírás (nem a partner által
    /// felvett árszabály): a varázsló Árak táblázatában nem jelenik meg, és ahol egy éjszakára
    /// van ilyen, ott a normál szabályok arra az éjszakára nem számítanak.
    /// </summary>
    public bool IsDayOverride { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>A tartomány hossza napokban — a rövidebb szabály erősebb.</summary>
    public int RangeDays => EndDate.DayNumber - StartDate.DayNumber + 1;

    public bool Covers(DateOnly night) => night >= StartDate && night <= EndDate;

    /// <summary>Csak megjelenítéshez: a szabály érvényessége lejárt-e a megadott naphoz képest.</summary>
    public bool IsExpired(DateOnly today) => EndDate < today;

    /// <summary>Egy éjszaka naptípusa a szabály szempontjából — ünnepnap > ünnepnap előtti nap >
    /// ünnepnap utáni nap > a hét napja, a magyar ünnepnaptár szerint.</summary>
    public static RuleDays DayFlagOf(DateOnly night)
    {
        if (HungarianHolidays.IsHoliday(night)) return RuleDays.Holiday;
        if (HungarianHolidays.IsHoliday(night.AddDays(1))) return RuleDays.PreHoliday;
        if (HungarianHolidays.IsHoliday(night.AddDays(-1))) return RuleDays.PostHoliday;
        return night.DayOfWeek switch
        {
            DayOfWeek.Monday => RuleDays.Monday,
            DayOfWeek.Tuesday => RuleDays.Tuesday,
            DayOfWeek.Wednesday => RuleDays.Wednesday,
            DayOfWeek.Thursday => RuleDays.Thursday,
            DayOfWeek.Friday => RuleDays.Friday,
            DayOfWeek.Saturday => RuleDays.Saturday,
            _ => RuleDays.Sunday
        };
    }

    /// <summary>A szabály a napra (dátum-tartomány ÉS bejelölt naptípus szerint) érvényes-e.</summary>
    public bool AppliesTo(DateOnly night) => Covers(night) && Days.HasFlag(DayFlagOf(night));

    /// <summary>Az adott létszámra megadott teljes éjszakai ár, vagy null, ha erre a létszámra nincs sor.</summary>
    public decimal? PriceFor(int guests) => OccupancyPrices.FirstOrDefault(p => p.GuestCount == guests)?.Price;

    /// <summary>
    /// Egy éjszaka ára az adott létszámra, ha a foglalás a "rövidebb foglalás engedélyezése"
    /// kivétellel jött létre (a foglalások közé szorult, a minimum éjszakánál rövidebb rés
    /// kitöltése) — ilyenkor a normál ár a sorhoz megadott felár-százalékkal drágább. Ha nincs
    /// felár megadva arra a létszámra, a normál ár érvényes (nincs pótdíj).
    /// </summary>
    public decimal? GapFillPriceFor(int guests)
    {
        var price = PriceFor(guests);
        if (price is null) return null;
        var pct = OccupancyPrices.FirstOrDefault(p => p.GuestCount == guests)?.GapFillSurchargePercent;
        return pct is decimal p && p > 0 ? price.Value * (1 + p / 100m) : price;
    }
}

/// <summary>Egy <see cref="RatePlan"/> egy konkrét létszámhoz tartozó teljes éjszakai ára.</summary>
public class RatePlanOccupancyPrice
{
    public int Id { get; set; }

    public int RatePlanId { get; set; }
    public RatePlan? RatePlan { get; set; }

    [Range(1, 100)]
    public int GuestCount { get; set; }

    public decimal Price { get; set; }

    /// <summary>
    /// Felár százalékban, ami akkor érvényesül, ha a foglalás a "rövidebb foglalás
    /// engedélyezése" (<see cref="RatePlan.AllowGapFill"/>) kivétellel, a minimum éjszakánál
    /// rövidebben jött létre. Null/0 = nincs felár. Csak akkor értelmezett, ha a szabályon az
    /// AllowGapFill be van kapcsolva.
    /// </summary>
    [Range(0, 500)]
    public decimal? GapFillSurchargePercent { get; set; }
}

/// <summary>Az idegenforgalmi adó számítási módja.</summary>
public enum TouristTaxMode
{
    /// <summary>Fix összeg: Ft / fő / éjszaka.</summary>
    PerPersonPerNight = 0,

    /// <summary>A szállásdíj százaléka.</summary>
    PercentOfPrice = 1
}

/// <summary>
/// Idegenforgalmi adó (IFA) beállítás szálláshelyenként. Foglaláskor a rendszer
/// automatikusan számolja és külön soron mutatja ki az adót.
/// </summary>
public class TouristTax
{
    public int Id { get; set; }

    public int PropertyId { get; set; }
    public Property? Property { get; set; }

    public bool IsActive { get; set; } = true;

    public TouristTaxMode Mode { get; set; } = TouristTaxMode.PerPersonPerNight;

    /// <summary>Ft/fő/éj összeg vagy százalék (a módtól függően).</summary>
    public decimal Amount { get; set; }

    /// <summary>Érvényesség (opcionális) — üresen mindig érvényes.</summary>
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }

    /// <summary>Ez alatti életkorú vendég mentes az adó alól (jellemzően 18).</summary>
    [Range(0, 100)]
    public int ExemptionAgeLimit { get; set; } = 18;

    /// <summary>További mentességi okok (szabad szöveg, soronként).</summary>
    [MaxLength(1000)]
    public string? ExemptionReasons { get; set; }

    public bool AppliesOn(DateOnly night) =>
        IsActive
        && (ValidFrom is null || night >= ValidFrom)
        && (ValidTo is null || night <= ValidTo);
}

/// <summary>Külső értékesítési csatorna.</summary>
public enum ChannelType
{
    BookingCom = 0,
    Airbnb = 1,
    SzallasHu = 2,
    Other = 9
}

/// <summary>
/// Csatorna-összerendelés a kétirányú szinkronhoz (Booking.com Extranet logika).
/// A külső azonosítók tárolása — a tényleges API-kapcsolat és webhook feldolgozás
/// erre az összerendelésre épül majd.
/// </summary>
public class ChannelMapping
{
    public int Id { get; set; }

    public int PropertyId { get; set; }
    public Property? Property { get; set; }

    /// <summary>Ha meg van adva, az összerendelés egy konkrét egységre (szobára) szól.</summary>
    public int? ApartmentId { get; set; }
    public Apartment? Apartment { get; set; }

    public ChannelType Channel { get; set; } = ChannelType.BookingCom;

    /// <summary>Booking Property ID (vagy a csatorna szálláshely-azonosítója).</summary>
    [MaxLength(100)]
    public string? ExternalPropertyId { get; set; }

    /// <summary>Room ID / Unit ID a csatornán.</summary>
    [MaxLength(100)]
    public string? ExternalRoomId { get; set; }

    /// <summary>Rate Plan ID a csatornán.</summary>
    [MaxLength(100)]
    public string? ExternalRatePlanId { get; set; }

    /// <summary>Channel ID (pl. a channel manager azonosítója).</summary>
    [MaxLength(100)]
    public string? ExternalChannelId { get; set; }

    /// <summary>A szinkron be van-e kapcsolva erre az összerendelésre.</summary>
    public bool SyncEnabled { get; set; }

    /// <summary>Webhook titok / megjegyzés a későbbi eseményvezérelt integrációhoz.</summary>
    [MaxLength(300)]
    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastSyncAtUtc { get; set; }
}
