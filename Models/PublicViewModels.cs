using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>A publikus kereső szűrője (tól-ig dátum, létszám, szobák).</summary>
public class StayFilter
{
    public DateOnly? Start { get; set; }
    public DateOnly? End { get; set; }

    [Range(1, 50)]
    public int Adults { get; set; } = 2;

    [Range(0, 50)]
    public int Children { get; set; }

    [Range(1, 20)]
    public int Rooms { get; set; } = 1;

    public bool HasDates => Start.HasValue && End.HasValue && End > Start;
    public int Guests => Adults + Children;
    public int Nights => HasDates ? End!.Value.DayNumber - Start!.Value.DayNumber : 0;
}

/// <summary>Egy apartman a publikus listában, a szűrés eredményével.</summary>
public class PublicUnitVm
{
    public Apartment Apartment { get; set; } = null!;

    /// <summary>A szűrt időszak teljes ára; null, ha nincs szűrés vagy nincs árszabály.</summary>
    public decimal? Price { get; set; }

    /// <summary>Idegenforgalmi adó erre a tartózkodásra (csak akkor, ha a szobának nincs
    /// külön ajánlata/kombója — azoknál a saját TouristTax mezőjük számít).</summary>
    public decimal TouristTax { get; set; }

    /// <summary>Szabad-e a szűrt időszakban (szűrés nélkül true).</summary>
    public bool Available { get; set; } = true;

    /// <summary>Ha nem foglalható, miért (naptár-szabály üzenete vagy "foglalt").</summary>
    public string? UnavailableReason { get; set; }

    /// <summary>Hány darab foglalható még ebből a szobatípusból a szűrt időszakra.</summary>
    public int AvailableUnits { get; set; } = 1;

    /// <summary>A szoba aktív foglalási típusai (üres = csak alapáron foglalható).</summary>
    public List<PublicOfferVm> Offers { get; set; } = new();

    /// <summary>Étkezés × feltétel kombinációk — a szoba minden foglalható változata
    /// külön sorban, kalkulált árral (Booking-stílusú szobatáblázat).</summary>
    public List<RoomComboVm> Combos { get; set; } = new();

    /// <summary>Ár nélküli (minden kombóban ingyen járó) feltételek megnevezései.</summary>
    public List<string> IncludedConditions { get; set; } = new();

    /// <summary>Ennyi vendégre szól a sor: a kért létszám és a szoba férőhelyének kisebbike.</summary>
    public int RowGuests { get; set; } = 1;
}

/// <summary>
/// Egy foglalható sor a szobatáblázatban: egy étkezési lehetőség + az árazott
/// feltételek egy részhalmaza. Az ár nélküli feltételek minden sorban benne vannak.
/// </summary>
public class RoomComboVm
{
    /// <summary>MealPlans flag (0 = ellátás nélkül).</summary>
    public int MealFlag { get; set; }

    public string MealLabel { get; set; } = string.Empty;

    /// <summary>A felárral választott feltételek flag-összege (0 = alap sor).</summary>
    public int PaidConditionFlags { get; set; }

    public List<string> PaidConditionLabels { get; set; } = new();

    /// <summary>Étkezés-felár: Ft / fő / éj (minden vendégre, minden éjszakára rászámolva).</summary>
    public decimal MealSurchargePerPersonPerNight { get; set; }

    /// <summary>Feltétel-felár: egyszeri fix díj — a foglalásra csak egyszer adódik hozzá,
    /// nem szorzódik a vendégek számával vagy az éjszakák számával.</summary>
    public decimal ConditionSurchargeFlat { get; set; }

    /// <summary>A teljes tartózkodás kalkulált ára erre a kombóra (alapár + felárak).</summary>
    public decimal? Price { get; set; }

    /// <summary>Idegenforgalmi adó erre a kombóra.</summary>
    public decimal TouristTax { get; set; }
}

public class PublicOfferVm
{
    public RoomOffer Offer { get; set; } = null!;
    public decimal? Price { get; set; }
    public decimal? NightlyPrice { get; set; }

    /// <summary>Idegenforgalmi adó erre az ajánlatra.</summary>
    public decimal TouristTax { get; set; }
}

public class PublicListVm
{
    public Workspace Partner { get; set; } = null!;
    public StayFilter Filter { get; set; } = new();
    public List<PublicUnitVm> Units { get; set; } = new();
}

/// <summary>Egy kártya a publikus apartman-választón (apartman VAGY önálló szoba).</summary>
public class PublicCardVm
{
    public bool IsProperty { get; set; }
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public int RoomCount { get; set; }
    public double? RatingAvg { get; set; }
    public int RatingCount { get; set; }

    /// <summary>NTAK regisztrációs szám és szálláshely-típus — a hirdetésen kötelező feltüntetni.</summary>
    public string? NtakRegNumber { get; set; }
    public string? NtakAccommodationType { get; set; }
}

/// <summary>A publikus kezdő (apartman-választó) oldal.</summary>
public class PublicIndexVm
{
    public Workspace Partner { get; set; } = null!;
    public StayFilter Filter { get; set; } = new();
    public List<PublicCardVm> Cards { get; set; } = new();
    public double? RatingAvg { get; set; }
    public int RatingCount { get; set; }
}

/// <summary>Az apartman (épület) Booking-stílusú részletoldala.</summary>
public class PublicPropertyVm
{
    public Workspace Partner { get; set; } = null!;
    public Property Property { get; set; } = null!;
    public StayFilter Filter { get; set; } = new();

    /// <summary>Az apartman szobái a szűrés eredményével (ár, szabad-e).</summary>
    public List<PublicUnitVm> Rooms { get; set; } = new();

    /// <summary>A szobák képei összefűzve — ez az apartman galériája.</summary>
    public List<PropertyPhoto> Photos { get; set; } = new();

    /// <summary>A szobák szolgáltatásainak uniója.</summary>
    public List<Amenity> Amenities { get; set; } = new();

    public double? RatingAvg { get; set; }
    public int RatingCount { get; set; }

    public bool ReviewsEnabled { get; set; }
    public List<ReviewCriterion> Criteria { get; set; } = new();
    public Dictionary<int, double> AverageByCriterion { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
}

public class PublicDetailsVm
{
    public Workspace Partner { get; set; } = null!;
    public Apartment Apartment { get; set; } = null!;
    public StayFilter Filter { get; set; } = new();

    /// <summary>A partner további szabad egységei ("szabad helyek") a szűrt időszakban.</summary>
    public List<PublicUnitVm> Units { get; set; } = new();

    /// <summary>Ez az apartman a szűrt időszakban foglalható-e és mennyiért.</summary>
    public PublicUnitVm? Selected { get; set; }

    public TimeOnly CheckIn { get; set; }
    public TimeOnly CheckOut { get; set; }

    // --- Értékelések (ha a partner bekapcsolta) ---
    public bool ReviewsEnabled { get; set; }
    public List<ReviewCriterion> Criteria { get; set; } = new();
    public Dictionary<int, double> AverageByCriterion { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();

    public double? RatingAvg { get; set; }
    public int RatingCount { get; set; }
}

/// <summary>Az értékelés-blokk (_PubReviews partial) modellje.</summary>
public class PubReviewsVm
{
    public int PartnerId { get; set; }
    public int? PropertyId { get; set; }
    public int ApartmentId { get; set; }
    public bool Enabled { get; set; }
    public double? Avg { get; set; }
    public int Count { get; set; }
    public List<ReviewCriterion> Criteria { get; set; } = new();
    public Dictionary<int, double> AverageByCriterion { get; set; } = new();
}

/// <summary>A foglaláshoz kötött, tokenes értékelő-oldal modellje.</summary>
public class ReviewFormVm
{
    public Workspace Partner { get; set; } = null!;
    public Booking Booking { get; set; } = null!;
    public List<ReviewCriterion> Criteria { get; set; } = new();
    public bool AlreadyReviewed { get; set; }
}

/// <summary>A foglalási űrlap (vendégadatok + rejtett foglalási paraméterek).</summary>
public class BookingFormVm
{
    public int PartnerId { get; set; }
    public int ApartmentId { get; set; }
    public DateOnly Start { get; set; }
    public DateOnly End { get; set; }
    public int Adults { get; set; } = 2;
    public int Children { get; set; }

    /// <summary>A választott foglalási típus (null = alap ár).</summary>
    public int? OfferId { get; set; }

    /// <summary>Hány szobát foglal ebből a típusból.</summary>
    [Range(1, 50)]
    public int Units { get; set; } = 1;

    [Required(ErrorMessage = "A vezetéknév kötelező.")]
    [MaxLength(100)]
    [Display(Name = "Vezetéknév")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Az utónév kötelező.")]
    [MaxLength(100)]
    [Display(Name = "Utónév")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Az e-mail cím kötelező.")]
    [EmailAddress(ErrorMessage = "Érvénytelen e-mail cím.")]
    [MaxLength(256)]
    [Display(Name = "E-mail cím")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "A település kötelező.")]
    [MaxLength(120)]
    [Display(Name = "Település")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "A cím kötelező.")]
    [MaxLength(200)]
    [Display(Name = "Cím")]
    public string Address { get; set; } = string.Empty;

    [MaxLength(20)]
    [Display(Name = "Irányítószám")]
    public string? Zip { get; set; }

    [Required(ErrorMessage = "Az ország kötelező.")]
    [MaxLength(100)]
    [Display(Name = "Ország")]
    public string Country { get; set; } = "Magyarország";

    [Required(ErrorMessage = "A telefonszám kötelező.")]
    [MaxLength(50)]
    [Display(Name = "Telefonszám")]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(2000)]
    [Display(Name = "Megjegyzés")]
    public string? Note { get; set; }

    [MaxLength(20)]
    [Display(Name = "Érkezés várható ideje")]
    public string? ArrivalWindow { get; set; }

    public bool AcceptHouseRules { get; set; }

    /// <summary>A foglalásban érintett szálláshely(ek) házirendje.</summary>
    public string? HouseRules { get; set; }

    // --- Megjelenítéshez töltődik (nem postolódik vissza kötelezően) ---
    public Workspace? Partner { get; set; }
    public Apartment? Apartment { get; set; }
    public decimal? Price { get; set; }

    /// <summary>Idegenforgalmi adó a tartózkodásra (külön soron jelenik meg).</summary>
    public decimal TouristTax { get; set; }

    /// <summary>Van-e egyáltalán aktív IFA-szabály a szálláshelyen — ha nincs, az ár nem tartalmazza az IFA-t.</summary>
    public bool TouristTaxConfigured { get; set; }

    /// <summary>Tételes árbontás (2 hétköznap × 10 000 Ft...), ha az új árszabályokból számolható.</summary>
    public List<Services.QuoteLine> Breakdown { get; set; } = new();

    /// <summary>Több szobás foglalás kiválasztása JSON-ként; a szerver mindig újra ellenőrzi.</summary>
    public string? Selection { get; set; }
    public List<BookingSelectionLineVm> SelectionLines { get; set; } = new();
}

public class BookingSelectionLineVm
{
    public int ApartmentId { get; set; }
    public int? OfferId { get; set; }
    public int Units { get; set; }
    public string ApartmentName { get; set; } = string.Empty;
    public string OfferLabel { get; set; } = string.Empty;
    public int MinimumGuests { get; set; }
    public int MaxGuestsPerUnit { get; set; }
    public int AssignedGuests { get; set; }
    public decimal Price { get; set; }
    public Apartment? Apartment { get; set; }

    /// <summary>A választott étkezés felára Ft/fő/éj — az árba beszámítva.</summary>
    public decimal MealSurchargePerPersonPerNight { get; set; }

    /// <summary>A választott árazott feltételek felára: egyszeri fix díj (szobánként egyszer).</summary>
    public decimal ConditionSurchargeFlat { get; set; }
}
