using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>
/// A szálláshely — a teljes ingatlan, a rendszer gyökere. Minden általános adat
/// (cím, GPS, leírások, képek, kapcsolattartó, vendéglátó egység, check-in/out,
/// takarítás, szolgáltatások, szabályzatok) itt él. A foglalható egységek
/// (Apartment) a szálláshely alá tartoznak: Apartman/Apartmanház esetén egyetlen
/// egység, Vendégház/Panzió esetén külön foglalható szobák.
/// </summary>
public class Property
{
    public int Id { get; set; }

    public int WorkspaceId { get; set; }
    public Workspace? Workspace { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>A szállás típusa — ez határozza meg a varázsló további lépéseit.</summary>
    public ApartmentType Type { get; set; } = ApartmentType.Apartman;

    /// <summary>Rövid ajánló szöveg (kártyákra, előnézetre).</summary>
    [MaxLength(500)]
    public string? ShortDescription { get; set; }

    /// <summary>Hosszú bemutatkozó leírás a részletoldalra.</summary>
    public string? Description { get; set; }

    // --- Cím ---
    [MaxLength(100)]
    public string Country { get; set; } = "Magyarország";

    [MaxLength(20)]
    public string? Zip { get; set; }

    [MaxLength(120)]
    public string? City { get; set; }

    [MaxLength(200)]
    public string? Street { get; set; }

    [MaxLength(20)]
    public string? HouseNumber { get; set; }

    /// <summary>GPS koordináták (térképhez, később csatorna-szinkronhoz).</summary>
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    // --- Kapcsolattartás ---
    [MaxLength(150)]
    public string? ContactName { get; set; }

    [MaxLength(256)]
    public string? ContactEmail { get; set; }

    [MaxLength(50)]
    public string? ContactPhone { get; set; }

    /// <summary>Vendéglátó egység (hivatalos adatok, NTAK) — Booking-logika szerint külön objektum.</summary>
    public int? HostUnitId { get; set; }
    public HostUnit? HostUnit { get; set; }

    // --- Időpontok (szállás szinten) ---
    public TimeOnly? CheckInFrom { get; set; }
    public TimeOnly? CheckInTo { get; set; }
    public TimeOnly? CheckOutFrom { get; set; }
    public TimeOnly? CheckOutTo { get; set; }

    // --- Takarítás (a szálláshely-varázsló „Takarítás” lépése) ---
    // Ez a takarítás EGYETLEN forrása: a foglalható egységen csak a hossz bírálható felül
    // (Apartment.CleaningMinutesOverride), minden más a szálláshelyre vonatkozik.

    /// <summary>Takarítás időtartama percben — ekkora blokk kerül a naptárba.</summary>
    [Range(0, 1440)]
    public int CleaningMinutes { get; set; } = 120;

    /// <summary>A takarítási idősáv a vendég érkezéséhez vagy a távozásához igazodik.</summary>
    public CleaningTiming CleaningTiming { get; set; } = CleaningTiming.BeforeCheckIn;

    /// <summary>
    /// Eltolás percben a horgonyponttól. Érkezés előtti takarításnál ennyivel a check-in ELŐTT
    /// fejeződik be, távozás utáninál ennyivel a check-out UTÁN kezdődik. 0 = pontosan a
    /// check-in / check-out időpontjához csatlakozik.
    /// </summary>
    [Range(0, 1440)]
    public int CleaningOffsetMinutes { get; set; }

    /// <summary>Ennyi perccel a takarítás kezdete előtt megy ki az emlékeztető email a
    /// takarítónak (0 = nincs email).</summary>
    [Range(0, 10080)]
    public int CleanerNotifyMinutesBefore { get; set; } = 120;

    // --- Takarító kontakt (ide megy az emlékeztető) ---
    [MaxLength(150)]
    public string? CleanerName { get; set; }

    [MaxLength(50)]
    public string? CleanerPhone { get; set; }

    [MaxLength(256)]
    public string? CleanerEmail { get; set; }

    /// <summary>A teljes szálláshely házirendje / szabályzatai.</summary>
    public string? HouseRules { get; set; }

    /// <summary>Az árak pénzneme — az árszabályok, étkezés-/feltétel-felárak és az IFA
    /// mind ebben a pénznemben értendők; a vendégoldalon is ez jelenik meg.</summary>
    public Currency Currency { get; set; } = Currency.HUF;

    /// <summary>
    /// Ez alatti életkorú gyermek díjmentes a szállásdíjban (nem csak az IFA-ban) — a
    /// szálláshely MINDEN foglalható egységére (apartman/szoba-típusra) egységesen érvényes.
    /// Foglaláskor ez adja a harmadik vendég-kategóriát ("X éves alatti gyermek") az
    /// alap felnőtt/gyerek választás mellett. Null = nincs ilyen kedvezmény.
    /// </summary>
    [Range(0, 100)]
    public int? FreeChildAgeLimit { get; set; }

    // --- Étkezés- és feltétel-árak ---
    /// <summary>Étkezés-árak JSON-ben: MealPlans flag → Ft/fő/éj (pl. {"1":3500,"2":6500}).
    /// A felár minden vendégre és minden éjszakára rászámolva adódik a szoba árához
    /// a vendégoldali kombó-árazásnál.</summary>
    [MaxLength(500)]
    public string? MealPricesJson { get; set; }

    /// <summary>Feltétel-felárak JSON-ben: BookingConditions flag → Ft, EGYSZERI fix díj
    /// (nem fő/éj-arányos — a foglalásra csak egyszer adódik hozzá).
    /// Ár nélküli feltétel minden kombóban benne van; árazott feltételből a
    /// vendégoldalon "vele / nélküle" kombók generálódnak.</summary>
    [MaxLength(1000)]
    public string? ConditionPricesJson { get; set; }

    public bool IsActive { get; set; } = true;

    public bool OffersBabyCot { get; set; }

    /// <summary>
    /// Egyedi URL-azonosító a szálláshelynek a partner saját namespace-én belül (pl.
    /// "z-jakab") — ha ki van töltve, a domain/{PartnerSlug}/{Slug} címen közvetlenül
    /// erre a szálláshelyre visz a link. Csak a partneren belül kell egyedinek lennie.
    /// </summary>
    [MaxLength(60)]
    public string? Slug { get; set; }

    // --- Varázsló állapota ---
    /// <summary>A legmagasabb lépés, ameddig a partner eljutott (1-től).</summary>
    public int WizardStep { get; set; } = 1;

    /// <summary>A varázsló végigért — a szállás teljesnek tekinthető.</summary>
    public bool WizardCompleted { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>A szálláshelyhez tartozó foglalható egységek (szobák vagy az egyetlen egység).</summary>
    public ICollection<Apartment> Rooms { get; set; } = new List<Apartment>();
    public ICollection<PropertyPhoto> Photos { get; set; } = new List<PropertyPhoto>();
    public ICollection<PropertyAmenity> Amenities { get; set; } = new List<PropertyAmenity>();
    public ICollection<RatePlan> RatePlans { get; set; } = new List<RatePlan>();
    public ICollection<ChannelMapping> ChannelMappings { get; set; } = new List<ChannelMapping>();
    public TouristTax? TouristTax { get; set; }

    /// <summary>Egyetlen foglalható egységből áll-e (Apartman, Apartmanház, Faház, Nyaraló).</summary>
    public bool IsSingleUnit => Type is ApartmentType.Apartman or ApartmentType.Apartmanhaz
        or ApartmentType.Fahaz or ApartmentType.Nyaralo;

    /// <summary>Vannak-e külön definiálható belső helyiségei (Apartmanház).</summary>
    public bool HasSpaces => Type == ApartmentType.Apartmanhaz;

    /// <summary>Étkezés-felárak (flag → Ft/fő/éj) a JSON-ból kibontva.</summary>
    public Dictionary<int, decimal> MealPrices() => FlagPrices.Parse(MealPricesJson);

    /// <summary>Feltétel-felárak (flag → Ft/fő/éj) a JSON-ból kibontva.</summary>
    public Dictionary<int, decimal> ConditionPrices() => FlagPrices.Parse(ConditionPricesJson);
}

/// <summary>Flag → ár (Ft/fő/éj) szótárak JSON-kezelése (étkezés- és feltétel-felárak).</summary>
public static class FlagPrices
{
    public static Dictionary<int, decimal> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new Dictionary<int, decimal>();
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<Dictionary<int, decimal>>(json)
                ?.Where(kv => kv.Value > 0)
                .ToDictionary(kv => kv.Key, kv => kv.Value) ?? new Dictionary<int, decimal>();
        }
        catch (System.Text.Json.JsonException)
        {
            return new Dictionary<int, decimal>();
        }
    }

    public static string? Serialize(IReadOnlyDictionary<int, decimal>? prices)
    {
        var filtered = prices?.Where(kv => kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value);
        return filtered is null || filtered.Count == 0
            ? null
            : System.Text.Json.JsonSerializer.Serialize(filtered);
    }
}

public class PropertyPhoto : IPublicPhoto
{
    public int Id { get; set; }

    public int PropertyId { get; set; }
    public Property? Property { get; set; }

    [Required, MaxLength(1000)]
    public string Url { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Caption { get; set; }

    /// <summary>Ez a kép a szálláshely borítóképe.</summary>
    public bool IsCover { get; set; }

    public int SortOrder { get; set; }
}

/// <summary>Kapcsolótábla: a szálláshely szintű szolgáltatások (wifi, parkoló, lift...).</summary>
public class PropertyAmenity
{
    public int PropertyId { get; set; }
    public Property? Property { get; set; }

    public int AmenityId { get; set; }
    public Amenity? Amenity { get; set; }
}
