using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>A foglalás forrása — a naptár színezéséhez és a csatorna-szinkronhoz.</summary>
public enum BookingSource
{
    /// <summary>Saját (a publikus oldalon a vendég adta le).</summary>
    Direct = 0,

    /// <summary>A partner rögzítette kézzel.</summary>
    Manual = 1,

    BookingCom = 2,
    Airbnb = 3,
    Other = 9
}

public enum BookingStatus
{
    /// <summary>Beérkezett, a partner jóváhagyására vár. A vendégek felé már foglaltnak látszik.</summary>
    Pending = 0,

    /// <summary>A partner jóváhagyta — véglegesen foglalt.</summary>
    Confirmed = 1,

    /// <summary>A partner elutasította (indoklással).</summary>
    Rejected = 2,

    /// <summary>Törölt/visszamondott foglalás.</summary>
    Cancelled = 3,

    /// <summary>A vendég kártyás fizetésre ment át — a szobát a HoldExpiresAtUtc időpontig
    /// ideiglenesen lefoglaljuk. Sikeres fizetéskor Confirmed lesz, különben PaymentExpired.</summary>
    AwaitingPayment = 4,

    /// <summary>A vendég nem fizetett (megszakította, vagy lejárt a fizetési idő) — a szoba felszabadult.</summary>
    PaymentExpired = 5
}

/// <summary>
/// Egy foglalás a vendég összes megadott adatával. A vendégadatokat itt tároljuk
/// (nem külön táblában), így a foglalás önmagában teljes és a naptárból megtekinthető.
/// </summary>
public class Booking
{
    public int Id { get; set; }

    /// <summary>6 jegyű, csak számjegyekből álló egyedi foglalási azonosító (pl. 482913) —
    /// a vendég és a szállásadó ezzel hivatkozik a foglalásra. Mentéskor az AppDbContext
    /// osztja ki automatikusan (lásd BookingNumbers).</summary>
    [MaxLength(6)]
    public string? BookingNumber { get; set; }

    public int WorkspaceId { get; set; }
    public Workspace? Workspace { get; set; }

    public int ApartmentId { get; set; }
    public Apartment? Apartment { get; set; }

    /// <summary>Érkezés napja.</summary>
    public DateOnly StartDate { get; set; }

    /// <summary>Távozás napja (a checkout napja — ez az éjszaka már nem foglalt).</summary>
    public DateOnly EndDate { get; set; }

    public int Adults { get; set; } = 1;
    public int Children { get; set; }

    /// <summary>
    /// A szálláshely FreeChildAgeLimit beállítása szerinti életkor alatti, díjmentes
    /// gyermekek száma — a foglaláskor felkínált harmadik vendég-kategória. Nem számít
    /// bele a fő/éj alapú szállásdíjba (lásd BookingEngine.QuoteStay).
    /// </summary>
    public int FreeChildren { get; set; }

    /// <summary>Hány szobát foglalt ebből a típusból (a szoba készletéből fogy).</summary>
    public int Units { get; set; } = 1;

    /// <summary>A választott foglalási típus azonosítója (szándékosan FK nélkül — a típus törölhető).</summary>
    public int? OfferId { get; set; }

    /// <summary>Több szoba együttes foglalásánál az összetartozó sorok azonosítója.</summary>
    public Guid? BookingGroupId { get; set; }

    /// <summary>A foglalási típus neve a foglalás pillanatában (pillanatkép).</summary>
    [MaxLength(200)]
    public string? OfferLabel { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    /// <summary>A foglaláskor kalkulált teljes ár (a napi árak összege, IFA nélkül).</summary>
    public decimal TotalPrice { get; set; }

    /// <summary>A foglaláskor kalkulált idegenforgalmi adó — külön soron jelenik meg.</summary>
    public decimal TouristTaxAmount { get; set; }

    /// <summary>A tételes árbontás pillanatképe JSON-ként (2 hétköznap × 10 000 Ft...).</summary>
    public string? PriceBreakdownJson { get; set; }

    /// <summary>Honnan érkezett a foglalás (saját, kézi, Booking.com, Airbnb...).</summary>
    public BookingSource Source { get; set; } = BookingSource.Direct;

    /// <summary>A csatorna foglalás-azonosítója (szinkronhoz).</summary>
    [MaxLength(100)]
    public string? ExternalRef { get; set; }

    // --- Vendégadatok (a kötelezőség az űrlapon érvényesül) ---
    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string City { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Address { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Zip { get; set; }

    [Required, MaxLength(100)]
    public string Country { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Note { get; set; }

    /// <summary>Érkezési idősáv óra felbontásban, pl. "14:00-15:00".</summary>
    [MaxLength(20)]
    public string? ArrivalWindow { get; set; }

    /// <summary>Elutasításkor a partner indoklása — bekerül az elutasító emailbe.</summary>
    [MaxLength(2000)]
    public string? RejectReason { get; set; }

    /// <summary>A jóváhagyáskor érvényes takarítási hossz (perc) — pillanatkép, hogy a
    /// szabály későbbi módosítása ne írja át a már legenerált naptárt.</summary>
    public int CleaningMinutes { get; set; } = 120;

    /// <summary>A jóváhagyáskor érvényes takarítási időzítés (érkezés előtt / távozás után) —
    /// szintén pillanatkép, mint a CleaningMinutes.</summary>
    public CleaningTiming CleaningTiming { get; set; } = CleaningTiming.BeforeCheckIn;

    /// <summary>A jóváhagyáskor érvényes eltolás percben a check-in / check-out időponttól.</summary>
    public int CleaningOffsetMinutes { get; set; }

    /// <summary>Mikor ment ki a takarítónak az emlékeztető email — null, amíg még nem küldtük.
    /// Ez akadályozza meg, hogy a háttérfolyamat minden körben újraküldje ugyanazt.</summary>
    public DateTime? CleanerNotifiedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Mikor döntött a partner (jóváhagyás/elutasítás).</summary>
    public DateTime? DecidedAtUtc { get; set; }

    /// <summary>
    /// Egyedi token az értékelés-kérő email linkjéhez — csak akkor jön létre, amikor a
    /// ReviewRequestJob ki is küldi a levelet (lásd ReviewRequestSentAtUtc).
    /// </summary>
    [MaxLength(64)]
    public string? ReviewToken { get; set; }

    /// <summary>Mikor ment ki az értékelés-kérő email — null, amíg még nem küldtük ki
    /// (a job csak jóváhagyott, már lezárult és korábban el nem küldött foglalásokra küld).</summary>
    public DateTime? ReviewRequestSentAtUtc { get; set; }

    // --- Online fizetés és lemondás ---

    /// <summary>Mit választott a vendég a véglegesítéskor: jóváhagyás kérése, 50% foglaló vagy teljes összeg.</summary>
    public PaymentChoice PaymentChoice { get; set; } = PaymentChoice.Approval;

    /// <summary>A kártyás fizetésre váró foglalás eddig tartja lefoglalva a szobát (AwaitingPayment).</summary>
    public DateTime? HoldExpiresAtUtc { get; set; }

    /// <summary>Ebből a foglalási sorból ténylegesen befizetett összeg (csoportos foglalásnál a sor része).</summary>
    public decimal PaidAmount { get; set; }

    public DateTime? PaidAtUtc { get; set; }

    /// <summary>A vendég által választott foglalási feltételek (pl. teljes visszatérítés) — pillanatkép.</summary>
    public BookingConditions Conditions { get; set; }

    /// <summary>A foglaláskor érvényes lemondási sávok JSON-ként (lásd CancellationPolicy) — pillanatkép,
    /// hogy a szabály későbbi módosítása ne írja át a már megkötött foglalást.</summary>
    public string? CancellationTiersJson { get; set; }

    /// <summary>Lemondáskor megtartott összeg (legfeljebb a befizetett összeg).</summary>
    public decimal? CancellationFee { get; set; }

    /// <summary>A vendégnek eddig visszautalt összeg.</summary>
    public decimal RefundedAmount { get; set; }

    public DateTime? CancelledAtUtc { get; set; }

    /// <summary>A vendég mondta-e le (a lemondó linkről), vagy a partner az adminból.</summary>
    public bool CancelledByGuest { get; set; }

    /// <summary>Egyedi token a vendég lemondó linkjéhez — csak kifizetett foglalásnál jön létre.</summary>
    [MaxLength(64)]
    public string? CancelToken { get; set; }

    /// <summary>A foglaláshoz rendelt konkrét szobák (csak szobaszámokkal felvett szobatípusnál).</summary>
    public ICollection<BookingRoomUnit> RoomUnits { get; set; } = new List<BookingRoomUnit>();
}

/// <summary>Kézi zárolás a naptárban (pl. karbantartás, saját használat).</summary>
public class CalendarBlock
{
    public int Id { get; set; }

    public int WorkspaceId { get; set; }
    public Workspace? Workspace { get; set; }

    public int ApartmentId { get; set; }
    public Apartment? Apartment { get; set; }

    public DateOnly StartDate { get; set; }

    /// <summary>Utolsó zárolt nap UTÁNI nap (exkluzív, mint a foglalásnál).</summary>
    public DateOnly EndDate { get; set; }

    [MaxLength(300)]
    public string? Note { get; set; }

    /// <summary>
    /// Hány egységet zárol a szobatípus készletéből (UnitCount). 0 = a TELJES készlet —
    /// ez a kézi zárolás jelentése (karbantartás, saját használat). A külső naptárból
    /// (iCal) importált foglalások 1-et zárolnak, mert egy esemény ott egy foglalás.
    /// </summary>
    public int Units { get; set; }

    /// <summary>Ha külső naptárból importáltuk, melyik iCal cím hozta (null = kézi zárolás).</summary>
    public int? IcalFeedId { get; set; }
    public IcalFeed? IcalFeed { get; set; }

    /// <summary>A külső esemény UID-ja — ez alapján ismerjük fel újraszinkronnál ugyanazt az eseményt.</summary>
    [MaxLength(300)]
    public string? ExternalUid { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Külső csatornáról érkezett-e (a naptárban másképp jelöljük, és kézzel nem törölhető).</summary>
    public bool IsExternal => IcalFeedId is not null;
}
