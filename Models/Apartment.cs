using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>A szálláshely fajtája (Booking-szerű típusok).</summary>
public enum ApartmentType
{
    Apartman = 0,
    Fahaz = 1,
    Nyaralo = 2,
    Panzio = 3,
    // A 4-es értéket megtartjuk, mert a korábbi adatbázisban ez volt a vendégház.
    Vendeghaz = 4,
    Apartmanhaz = 5,
    // Több szobás, mint a panzió — szobatípusok darabszámmal és konkrét szobaszámokkal.
    Szalloda = 6
}

/// <summary>Az ár értelmezése: éjszakánként vagy főnként/éj.</summary>
public enum PriceMode
{
    PerNight = 0,
    PerPerson = 1
}

/// <summary>A szálláshely árainak pénzneme.</summary>
public enum Currency
{
    HUF = 0,
    EUR = 1
}

/// <summary>Étkezési lehetőségek — több is választható (flags).
/// (Az All Inclusive kivezetve: a Teljes ellátás fedi le.)</summary>
[Flags]
public enum MealPlans
{
    None = 0,
    Breakfast = 1,
    HalfBoard = 2,
    FullBoard = 4
}

/// <summary>Foglalási feltételek — több is választható (flags).</summary>
[Flags]
public enum BookingConditions
{
    None = 0,

    /// <summary>Ingyenes lemondás.</summary>
    FreeCancellation = 1,

    /// <summary>Teljes visszatérítés.</summary>
    FullRefund = 2,

    /// <summary>Részleges visszatérítés.</summary>
    PartialRefund = 4,

    /// <summary>Nem visszatéríthető.</summary>
    NonRefundable = 8,

    /// <summary>Rugalmas átfoglalás.</summary>
    FlexibleRebooking = 16,

    /// <summary>Azonnali fizetés szükséges.</summary>
    InstantPayment = 32,

    /// <summary>Helyszíni fizetés.</summary>
    OnSitePayment = 64
}

/// <summary>Az Apartmanház belső helyiségeinek típusa.</summary>
public enum SpaceType
{
    Haloszoba = 0,
    Nappali = 1,
    Furdoszoba = 2,
    Wc = 3,
    Konyha = 4,
    Etkezo = 5,
    Terasz = 6,
    Erkely = 7,
    Gardrob = 8,
    Dolgozoszoba = 9,
    Gyerekszoba = 10,
    Mosokonyha = 11,
    Tarolo = 12,
    Egyeb = 99
}

/// <summary>
/// Egy kiadható egység (apartman, faház, nyaraló, szoba...). A partner a törzsben
/// veszi fel; a férőhely az ágyakból kalkulálódik (ágytípus kapacitás × darab).
/// </summary>
public class Apartment
{
    public int Id { get; set; }

    public int WorkspaceId { get; set; }
    public Workspace? Workspace { get; set; }

    /// <summary>A vendégház, amelyhez ez a szoba tartozik. Null = önálló egység.</summary>
    public int? PropertyId { get; set; }
    public Property? Property { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public ApartmentType Type { get; set; } = ApartmentType.Apartman;

    /// <summary>Rövid ajánló szöveg.</summary>
    [MaxLength(500)]
    public string? ShortDescription { get; set; }

    /// <summary>Hosszú leírás — a publikus részletoldalon jelenik meg.</summary>
    public string? Description { get; set; }

    /// <summary>
    /// Vendégház, faház vagy nyaraló helyiségeinek és elrendezésének leírása
    /// (hálók, ágyak helyiségenként, nappali, kanapé, konyha stb.).
    /// </summary>
    public string? LayoutDescription { get; set; }

    [Range(0, 50)]
    public int BedroomCount { get; set; }

    [Range(0, 50)]
    public int BathroomCount { get; set; }

    [Range(0, 50)]
    public int LivingRoomCount { get; set; }

    /// <summary>A szálláshelyhez tartozó egyedi házirend.</summary>
    public string? HouseRules { get; set; }

    // --- Pontos helyszín (a Google Maps beágyazás is ebből épül) ---
    [MaxLength(100)]
    public string Country { get; set; } = "Magyarország";

    [MaxLength(20)]
    public string? Zip { get; set; }

    [MaxLength(120)]
    public string? City { get; set; }

    [MaxLength(200)]
    public string? Street { get; set; }

    // --- Árazás ---
    public PriceMode PriceMode { get; set; } = PriceMode.PerPerson;

    /// <summary>Hozzárendelt (elnevezett) árszabály — ebből generálódnak a napi árak.</summary>
    public int? PriceRuleId { get; set; }
    public PriceRule? PriceRule { get; set; }

    /// <summary>Hozzárendelt naptár-szabály (mikor adható ki, min/max éj, takarítás...).</summary>
    public int? AvailabilityRuleId { get; set; }
    public AvailabilityRule? AvailabilityRule { get; set; }

    // --- Apartman-szintű felülbírálások a naptár-szabályhoz képest ---
    // (pl. nagyobb szoba → hosszabb takarítás). Ha null, a szabály értéke érvényes.
    public int? CleaningMinutesOverride { get; set; }
    public TimeOnly? CheckInTimeOverride { get; set; }
    public TimeOnly? CheckOutTimeOverride { get; set; }

    /// <summary>Hány ilyen szoba van (készlet) — ennyit lehet egyszerre kiadni. Ha a típushoz
    /// szobaszámok tartoznak (<see cref="RoomUnits"/>), az aktív szobák száma.</summary>
    public int UnitCount { get; set; } = 1;

    /// <summary>A típusba tartozó konkrét szobák (szobaszámok) — üres, ha csak darabszám van.</summary>
    public ICollection<RoomUnit> RoomUnits { get; set; } = new List<RoomUnit>();

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Titkos, véletlen azonosító az egység PUBLIKUS iCal exportjához
    /// (/ical/{token}.ics). Ezt a címet másolja be a partner a Booking.com és a
    /// Szállás.hu extranetjébe, hogy ott is lássák a nálunk foglalt napokat.
    /// Magától jön létre (IcalService.EnsureTokensAsync) — beállítani nem kell.
    /// </summary>
    [MaxLength(64)]
    public string? IcalToken { get; set; }

    /// <summary>
    /// Titkos, véletlen azonosító a TAKARÍTÓ naptárához (/takaritas/{token}). A partner ezt a
    /// linket küldi tovább a takarítónak: bejelentkezés nélkül, csak a takarítási időpontokat
    /// mutatja — vendégadatot nem. Magától jön létre (CleaningService.EnsureTokensAsync),
    /// és a Takarítás oldalon bármikor újragenerálható (a régi link azonnal érvénytelen lesz).
    /// </summary>
    [MaxLength(64)]
    public string? CleanerToken { get; set; }

    public bool OffersBabyCot { get; set; }

    // --- Kiságy / pótágy ---
    /// <summary>Hány kiságy helyezhető el (0 = nem kiságyazható).</summary>
    [Range(0, 10)]
    public int ExtraCotCount { get; set; }

    /// <summary>Pótágy elhelyezhető.</summary>
    public bool ExtraBedAllowed { get; set; }

    // --- Szoba-jellemzők (vendégház/panzió szobáinál) ---
    public bool HasPrivateBathroom { get; set; }
    public bool HasPrivateWc { get; set; }
    public bool HasBalcony { get; set; }

    /// <summary>Szobaméret / alapterület m²-ben.</summary>
    public decimal? SizeSqm { get; set; }

    /// <summary>Étkezési lehetőségek (több is választható, All Inclusive-ig).</summary>
    public MealPlans MealOptions { get; set; } = MealPlans.None;

    /// <summary>Foglalási feltételek (lemondás, visszatérítés, fizetés).</summary>
    public BookingConditions Conditions { get; set; } = BookingConditions.None;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<ApartmentPhoto> Photos { get; set; } = new List<ApartmentPhoto>();
    public ICollection<ApartmentBed> Beds { get; set; } = new List<ApartmentBed>();
    public ICollection<ApartmentSpace> Spaces { get; set; } = new List<ApartmentSpace>();
    public ICollection<ApartmentAmenity> Amenities { get; set; } = new List<ApartmentAmenity>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<RoomOffer> Offers { get; set; } = new List<RoomOffer>();

    /// <summary>A külső csatornák (Booking.com, Szállás.hu...) ide bemásolt iCal címei.</summary>
    public ICollection<IcalFeed> IcalFeeds { get; set; } = new List<IcalFeed>();

    /// <summary>Férőhely az ágytípusok kapacitása és darabszáma alapján.</summary>
    public int MaxGuests => Beds.Sum(b => (b.BedType?.Capacity ?? 0) * b.Count);
}

/// <summary>
/// Az egészében kiadható Apartmanház (vagy faház/nyaraló) belső helyisége.
/// NEM külön foglalható — csak a szállás bemutatására szolgál.
/// </summary>
public class ApartmentSpace
{
    public int Id { get; set; }

    public int ApartmentId { get; set; }
    public Apartment? Apartment { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>A helyiség típusa (hálószoba, nappali, fürdőszoba...).</summary>
    public SpaceType Type { get; set; } = SpaceType.Haloszoba;

    [Range(1, 100)]
    public int Count { get; set; } = 1;

    /// <summary>Alapterület m²-ben.</summary>
    public decimal? AreaSqm { get; set; }

    /// <summary>Rövid leírás a helyiségről.</summary>
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>Férőhely a helyiségben (0 = nem alvóhely). Ha vannak ágyak, azokból számítjuk.</summary>
    [Range(0, 50)]
    public int Capacity { get; set; }

    public int SortOrder { get; set; }

    public ICollection<ApartmentSpaceBed> Beds { get; set; } = new List<ApartmentSpaceBed>();
    public ICollection<ApartmentSpacePhoto> Photos { get; set; } = new List<ApartmentSpacePhoto>();

    /// <summary>Effektív férőhely: az ágyakból számítva, vagy a kézzel megadott érték.</summary>
    public int EffectiveCapacity => Beds.Any()
        ? Beds.Sum(b => (b.BedType?.Capacity ?? 0) * b.Count)
        : Capacity;
}

/// <summary>Kép egy Apartmanház-helyiséghez.</summary>
public class ApartmentSpacePhoto : IPublicPhoto
{
    public int Id { get; set; }

    public int ApartmentSpaceId { get; set; }
    public ApartmentSpace? ApartmentSpace { get; set; }

    [Required, MaxLength(1000)]
    public string Url { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Caption { get; set; }

    public int SortOrder { get; set; }
}

/// <summary>Ágytípus egy Apartmanház adott helyiségében.</summary>
public class ApartmentSpaceBed
{
    public int Id { get; set; }

    public int ApartmentSpaceId { get; set; }
    public ApartmentSpace? ApartmentSpace { get; set; }

    public int BedTypeId { get; set; }
    public BedType? BedType { get; set; }

    [Range(1, 100)]
    public int Count { get; set; } = 1;
}

/// <summary>Egy kép az apartmanhoz (URL — később feltöltés is jöhet).</summary>
public class ApartmentPhoto : IPublicPhoto
{
    public int Id { get; set; }

    public int ApartmentId { get; set; }
    public Apartment? Apartment { get; set; }

    [Required]
    [MaxLength(1000)]
    public string Url { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Caption { get; set; }

    /// <summary>Ez a kép a szoba borítóképe.</summary>
    public bool IsCover { get; set; }

    public int SortOrder { get; set; }
}

/// <summary>Ágytípus + darabszám egy apartmanban — ebből kalkulálódik a férőhely.</summary>
public class ApartmentBed
{
    public int Id { get; set; }

    public int ApartmentId { get; set; }
    public Apartment? Apartment { get; set; }

    public int BedTypeId { get; set; }
    public BedType? BedType { get; set; }

    public int Count { get; set; } = 1;
}

/// <summary>
/// Ágytípus-törzs. A globális (WorkspaceId = null) elemeket a rendszer adja,
/// de a munkaterület sajátot is felvehet — az oldal "megjegyzi" a korábban megadottakat.
/// </summary>
public class BedType
{
    public int Id { get; set; }

    /// <summary>null = globális, rendszer-szintű típus; egyébként a munkaterület sajátja.</summary>
    public int? WorkspaceId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Hány fő alszik rajta (franciaágy = 2, egyszemélyes = 1...).</summary>
    public int Capacity { get; set; } = 1;
}

/// <summary>Hol értelmezhető egy szolgáltatás: a szálláshelyen, a szobában, vagy mindkettőn.</summary>
public enum AmenityScope
{
    /// <summary>Szálláshely-szintű (parkoló, lift, kert, akadálymentesítés...).</summary>
    Property = 0,

    /// <summary>Szoba-szintű (TV, klíma, hajszárító, kávéfőző...).</summary>
    Room = 1,

    /// <summary>Mindkét szinten értelmezhető (pl. WiFi).</summary>
    Both = 2
}

/// <summary>Szolgáltatás-katalógus (wifi, klíma, hűtő... — Booking-szerű kategorizált lista, seedelve).</summary>
public class Amenity
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Emoji/ikon a megjelenítéshez.</summary>
    [MaxLength(20)]
    public string? Icon { get; set; }

    /// <summary>Kategória (Általános, Fürdőszoba, Konyha, Szórakozás, Kültér, Gyermekek, Akadálymentesség).</summary>
    [MaxLength(100)]
    public string? Category { get; set; }

    /// <summary>Szálláshely- vagy szoba-szintű szolgáltatás-e (a varázsló ez alapján válogat).</summary>
    public AmenityScope Scope { get; set; } = AmenityScope.Property;

    public int SortOrder { get; set; }

    /// <summary>Az elektromos autótöltés katalógus-tétele — mellé a szálláshelyen díj
    /// (<see cref="Property.EvChargingPricePerKwh"/>) adható meg.</summary>
    public const string EvChargingName = "Elektromos autótöltési lehetőség";

    /// <summary>A tétel korábbi neve (a DataUpgrade erről nevezi át).</summary>
    public const string LegacyEvChargingName = "Elektromos jármű töltőpont";

    public bool IsEvCharging => Name == EvChargingName;
}

/// <summary>Kapcsolótábla: melyik apartmanban melyik szolgáltatás érhető el.</summary>
public class ApartmentAmenity
{
    public int ApartmentId { get; set; }
    public Apartment? Apartment { get; set; }

    public int AmenityId { get; set; }
    public Amenity? Amenity { get; set; }
}
