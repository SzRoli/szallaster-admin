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

    /// <summary>Az elektromos autótöltés díja (a szállás pénznemében / kWh) — csak akkor
    /// értelmezett, ha a szálláshely szolgáltatásai közt be van jelölve az
    /// <see cref="Amenity.EvChargingName"/> tétel. Null = nincs megadva díj.</summary>
    [Range(0, 1_000_000)]
    public decimal? EvChargingPricePerKwh { get; set; }

    /// <summary>A szálláshely címkéi (pl. „Akció”, „Új”) JSON-ben — lásd <see cref="PropertyTag"/>.
    /// Legfeljebb egy lehet aktív: az jelenik meg a vendégoldali kártya képének bal felső sarkában.</summary>
    public string? TagsJson { get; set; }

    // --- Étkezés- és feltétel-árak ---
    /// <summary>Étkezés-árak JSON-ben: MealPlans flag → Ft/fő/éj (pl. {"1":3500,"2":6500}).
    /// A felár minden vendégre és minden éjszakára rászámolva adódik a szoba árához
    /// a vendégoldali kombó-árazásnál.</summary>
    [MaxLength(500)]
    public string? MealPricesJson { get; set; }

    /// <summary>Feltétel-felárak JSON-ben: BookingConditions flag → { mode, amount }, ahol a
    /// mód vagy a szállásár %-a, vagy Ft/fő/éj (lásd <see cref="ConditionPrice"/>).
    /// Ár nélküli feltétel minden kombóban benne van; árazott feltételből a
    /// vendégoldalon "vele / nélküle" kombók generálódnak.</summary>
    [MaxLength(1000)]
    public string? ConditionPricesJson { get; set; }

    /// <summary>Foglalási mód: csak jóváhagyásos, csak kártyás fizetéses, vagy mindkettő (a vendég választ).</summary>
    public BookingMode BookingMode { get; set; } = BookingMode.ApprovalOnly;

    /// <summary>Lemondási sávok feltételenként (BookingConditions flag → sávok) JSON-ként — lásd CancellationPolicy.</summary>
    public string? CancellationTiersJson { get; set; }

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

    /// <summary>Feltétel-felárak (flag → % vagy Ft/fő/éj) a JSON-ból kibontva.</summary>
    public Dictionary<int, ConditionPrice> ConditionPrices() => ConditionPrice.Parse(ConditionPricesJson);

    /// <summary>A címkék a JSON-ból kibontva.</summary>
    public List<PropertyTag> Tags() => PropertyTag.Parse(TagsJson);

    /// <summary>Az aktív (a vendégoldalon megjelenő) címke, ha van.</summary>
    public PropertyTag? ActiveTag() => Tags().FirstOrDefault(t => t.Active);
}

/// <summary>A címke megjelenése a kártya képének bal felső sarkában.</summary>
public enum PropertyTagStyle
{
    /// <summary>Masni / szalag a sarokban.</summary>
    Ribbon = 0,

    /// <summary>45 fokban átlósan átfutó, vastag sáv a sarkon.</summary>
    Diagonal = 1
}

/// <summary>Egy szálláshely-címke: felirat + háttér- és betűszín + megjelenési forma.</summary>
public sealed class PropertyTag
{
    /// <summary>Rövid, a szálláshelyen belül egyedi azonosító (a szerkesztéshez/törléshez).</summary>
    public string Id { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string BgColor { get; set; } = "#c0392b";
    public string TextColor { get; set; } = "#ffffff";
    public PropertyTagStyle Style { get; set; } = PropertyTagStyle.Ribbon;

    /// <summary>Ez a címke jelenik meg a vendégoldalon (egyszerre legfeljebb egy).</summary>
    public bool Active { get; set; }

    public const int MaxTextLength = 30;
    public const int MaxTags = 20;

    private static readonly System.Text.RegularExpressions.Regex HexColor =
        new("^#[0-9a-fA-F]{6}$", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Csak #rrggbb színt engedünk tovább — a szín inline stílusba kerül.</summary>
    public static string SafeColor(string? color, string fallback) =>
        color is not null && HexColor.IsMatch(color) ? color : fallback;

    public static List<PropertyTag> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new List<PropertyTag>();
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<List<PropertyTag>>(json, JsonOptions)?
                .Where(t => !string.IsNullOrWhiteSpace(t.Text))
                .ToList() ?? new List<PropertyTag>();
        }
        catch (System.Text.Json.JsonException)
        {
            return new List<PropertyTag>();
        }
    }

    /// <summary>Tisztítás (üres felirat ki, hossz/szín korlát, egyetlen aktív) + JSON.</summary>
    public static string? Serialize(IEnumerable<PropertyTag>? tags)
    {
        var activeSeen = false;
        var clean = (tags ?? Enumerable.Empty<PropertyTag>())
            .Where(t => !string.IsNullOrWhiteSpace(t.Text))
            .Take(MaxTags)
            .Select(t =>
            {
                var active = t.Active && !activeSeen;
                activeSeen |= active;
                var text = t.Text.Trim();
                return new PropertyTag
                {
                    Id = string.IsNullOrWhiteSpace(t.Id) ? Guid.NewGuid().ToString("N")[..8] : t.Id.Trim(),
                    Text = text.Length > MaxTextLength ? text[..MaxTextLength] : text,
                    BgColor = SafeColor(t.BgColor, "#c0392b"),
                    TextColor = SafeColor(t.TextColor, "#ffffff"),
                    Style = Enum.IsDefined(t.Style) ? t.Style : PropertyTagStyle.Ribbon,
                    Active = active
                };
            })
            .ToList();
        return clean.Count == 0 ? null : System.Text.Json.JsonSerializer.Serialize(clean, JsonOptions);
    }

    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions =
        new(System.Text.Json.JsonSerializerDefaults.Web);
}

/// <summary>A feltétel-felár megadási módja.</summary>
public enum ConditionPriceMode
{
    /// <summary>Ft (vagy €) / fő / éj — minden vendégre és minden éjszakára rászámolva.</summary>
    PerPersonPerNight = 0,

    /// <summary>A szállás árának ennyi %-a.</summary>
    Percent = 1
}

/// <summary>Egy foglalási feltétel felára: a szállásár %-a vagy Ft/fő/éj.</summary>
public sealed class ConditionPrice
{
    /// <summary>A varázslóból kivezetett feltételek (ingyenes lemondás, azonnali és helyszíni
    /// fizetés) — ezek nem választhatók, és a régi adatokból sem olvassuk be őket.</summary>
    public const BookingConditions Retired = BookingConditions.FreeCancellation
        | BookingConditions.InstantPayment | BookingConditions.OnSitePayment;

    public ConditionPriceMode Mode { get; set; }
    public decimal Amount { get; set; }

    /// <summary>A felár összege a tartózkodásra: % esetén a szállásárból, Ft/fő/éj esetén
    /// a létszámból és az éjszakák számából.</summary>
    public decimal SurchargeFor(decimal stayPrice, int guests, int nights) => Mode == ConditionPriceMode.Percent
        ? stayPrice * Amount / 100m
        : Amount * Math.Max(1, guests) * Math.Max(0, nights);

    /// <summary>JSON → szótár. A régi formátum (flag → szám) Ft/fő/éj értékként olvasódik be.</summary>
    public static Dictionary<int, ConditionPrice> Parse(string? json)
    {
        var result = new Dictionary<int, ConditionPrice>();
        if (string.IsNullOrWhiteSpace(json)) return result;
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (!int.TryParse(prop.Name, out var flag) || (flag & (int)Retired) != 0) continue;
                var price = prop.Value.ValueKind == System.Text.Json.JsonValueKind.Number
                    ? new ConditionPrice { Mode = ConditionPriceMode.PerPersonPerNight, Amount = prop.Value.GetDecimal() }
                    : System.Text.Json.JsonSerializer.Deserialize<ConditionPrice>(prop.Value, JsonOptions);
                if (price is { Amount: > 0 }) result[flag] = price;
            }
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or InvalidOperationException or FormatException)
        {
            return new Dictionary<int, ConditionPrice>();
        }
        return result;
    }

    public static string? Serialize(IReadOnlyDictionary<int, ConditionPrice>? prices)
    {
        var filtered = prices?
            .Where(kv => kv.Value is { Amount: > 0 } && (kv.Key & (int)Retired) == 0)
            .ToDictionary(kv => kv.Key, kv => kv.Value);
        return filtered is null || filtered.Count == 0
            ? null
            : System.Text.Json.JsonSerializer.Serialize(filtered, JsonOptions);
    }

    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions =
        new(System.Text.Json.JsonSerializerDefaults.Web);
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
