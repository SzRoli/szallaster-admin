using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>
/// Hónap-alapú árszabály — a rugalmas árkezelés magja. Egy szálláshelyhez (vagy
/// azon belül egy konkrét foglalható egységhez) korlátlan számú szabály vehető
/// fel: az alap szabály egész évben él, a szezonális szabályok hónap-tartományra
/// (pl. júniustól augusztusig) szólnak és minden évben ismétlődnek. A napi ár a
/// napra illeszkedő LEGSZŰKEBB aktív szabályból számítódik (a szezonális felülírja
/// az egész éveset), azonos szűkösségnél a magasabb (szigorúbb) ár nyer.
/// Az árszabályok egyben a foglalhatóságot is jelentik: ha egy éjszakát nem fed
/// le aktív szabály, arra az éjszakára nem indítható foglalás.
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

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Opcionális szezon-címke (Előszezon, Főszezon, Téli szezon...) — csak az áttekintést segíti.</summary>
    [MaxLength(100)]
    public string? SeasonLabel { get; set; }

    /// <summary>Egész évben érvényes (alap szabály) — ilyenkor a hónap-tartomány nem számít.</summary>
    public bool AllYear { get; set; } = true;

    /// <summary>A tartomány első hónapja (1–12, befoglaló). Átforduló tartomány is lehet (pl. 11 → 2).</summary>
    [Range(1, 12)]
    public int MonthFrom { get; set; } = 1;

    /// <summary>A tartomány utolsó hónapja (1–12, befoglaló).</summary>
    [Range(1, 12)]
    public int MonthTo { get; set; } = 12;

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

    public bool IsActive { get; set; } = true;

    // --- Napi árak (Ft/éj). A hétköznapi ár a kötelező alap; a többi üresen
    // a hétköznapi árra esik vissza. Az ünnepnapi logika a magyar ünnepnaptárból jön. ---
    public decimal WeekdayPrice { get; set; }
    public decimal? FridayPrice { get; set; }
    public decimal? SaturdayPrice { get; set; }
    public decimal? SundayPrice { get; set; }
    public decimal? HolidayPrice { get; set; }

    /// <summary>Ünnepnap előtti nap ára.</summary>
    public decimal? PreHolidayPrice { get; set; }

    /// <summary>Ünnepnap utáni nap ára.</summary>
    public decimal? PostHolidayPrice { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>A tartomány szélessége hónapokban — a szűkebb szabály erősebb (egész év = 12).</summary>
    public int RangeMonths => AllYear ? 12
        : MonthFrom <= MonthTo ? MonthTo - MonthFrom + 1
        : 12 - MonthFrom + MonthTo + 1; // átforduló tartomány (pl. 11 → 2)

    public bool Covers(DateOnly night) => AllYear
        || (MonthFrom <= MonthTo
            ? night.Month >= MonthFrom && night.Month <= MonthTo
            : night.Month >= MonthFrom || night.Month <= MonthTo);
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
