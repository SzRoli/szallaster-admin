using System.Text.Json;
using System.Text.Json.Serialization;
using foglalas.Services;

namespace foglalas.Models;

/// <summary>
/// A partner KÖZÖS design-beállítása: téma (színek/betűk), márka, fejléc-menü, lábléc és a
/// foglalás-gomb szövege/linkje. Ezt minden Page (aloldal) örökli — egy helyen szerkesztve
/// (Editor "Design" csoportjai) az összes oldalon és a foglalási felületen is azonnal
/// érvényesül, nem kell minden aloldalba újra beállítani. Partnerenként egy Site sorban,
/// a Site.JsonModel mezőben tárolódik.
/// </summary>
public class SiteContent
{
    public ThemeSettings Theme { get; set; } = new();
    public BrandSettings Brand { get; set; } = new();
    public List<MenuItem> Menu { get; set; } = new();
    /// <summary>A vendégoldali szállásoldal testreszabása (színek + blokkok ki/be).</summary>
    public PropertyPageSettings PropertyPage { get; set; } = new();

    public string CtaLabel { get; set; } = "FOGLALÁS";
    public string CtaHref { get; set; } = "#foglalas";
    public FooterSettings Footer { get; set; } = new();

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public string ToJson() => JsonSerializer.Serialize(this, JsonOpts);

    public static SiteContent FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new SiteContent();
        try
        {
            return JsonSerializer.Deserialize<SiteContent>(json, JsonOpts) ?? new SiteContent();
        }
        catch
        {
            return new SiteContent();
        }
    }

    /// <summary>Egy partner kezdő design-ja, hogy a szerkesztő ne üresen induljon.</summary>
    public static SiteContent CreateDefault(string brandName, int partnerId, string? partnerSlug = null)
    {
        var name = string.IsNullOrWhiteSpace(brandName) ? "ÚJ OLDAL" : brandName.Trim();
        // A foglalási rendszer publikus oldala — a FOGLALÁS gombok/menüpont ide visznek,
        // így azonnal működik a foglalás. Ha a partnernek van vendéglink-azonosítója,
        // a szép URL-t használjuk a numerikus helyett.
        var bookingUrl = Slugs.BookingUrl(partnerId, partnerSlug);
        return new SiteContent
        {
            Brand = new BrandSettings { Name = name.ToUpperInvariant(), Sub = "szállás" },
            Menu = new List<MenuItem>
            {
                new() { Label = "Kezdőlap", Href = "#" },
                new() { Label = "Rólunk", Href = "#rolunk" },
                new() { Label = "Galéria", Href = "#galeria" },
                new() { Label = "Foglalás", Href = bookingUrl },
            },
            CtaLabel = "FOGLALÁS",
            CtaHref = bookingUrl,
            Footer = new FooterSettings { Visible = true, ShowMenu = true }
        };
    }
}

public class ThemeSettings
{
    public string Palette { get; set; } = "forest";
    public bool Animations { get; set; } = true;
    public string? PrimaryColor { get; set; }
    public string? AccentColor { get; set; }
    public string? HeadingColor { get; set; }
    public string? TextColor { get; set; }
    public string? BgColor { get; set; }
    public string HeadingFont { get; set; } = "Cormorant Garamond";
    public string BodyFont { get; set; } = "Jost";
    public int CornerRadius { get; set; }
}

/// <summary>
/// A vendégoldali SZÁLLÁSOLDAL (foglalási felület) testreszabása. A színek üresen hagyva a
/// <see cref="ThemeSettings"/> értékeiből származnak — csak akkor kell ide beírni valamit, ha
/// ezen az egy oldalon el akarsz térni a többitől. A kapcsolókkal blokkonként ki-be lehet
/// kapcsolni a szállásoldal részeit.
/// </summary>
public class PropertyPageSettings
{
    // --- Színek (üres = a Téma színeiből) ---
    /// <summary>A kártyák (szoba-sorok, oldalsáv-dobozok) háttere. Alap: fehér.</summary>
    public string? SurfaceColor { get; set; }

    /// <summary>Az „árban van” pipák és kedvező feltételek színe. Alap: #3c8a5a.</summary>
    public string? SuccessColor { get; set; }

    /// <summary>Figyelmeztetések („utolsó szoba”, „nem foglalható”). Alap: #b03636.</summary>
    public string? WarningColor { get; set; }

    /// <summary>A foglalási összesítő doboz háttere. Alap: a téma elsődleges színe.</summary>
    public string? SummaryBgColor { get; set; }

    /// <summary>A foglalási összesítő szövegszíne. Alap: fehér.</summary>
    public string? SummaryTextColor { get; set; }

    /// <summary>A „Foglalás véglegesítése” gomb háttérszíne. Alap: a téma kiemelő színe.</summary>
    public string? ButtonColor { get; set; }

    /// <summary>A „Foglalás véglegesítése” gomb szövegszíne. Alap: fehér.</summary>
    public string? ButtonTextColor { get; set; }

    // --- Címsor és szövegek ---
    /// <summary>A szállás címének (fő címsor) színe. Alap: a téma címsor-színe.</summary>
    public string? TitleColor { get; set; }

    /// <summary>Linkek színe (morzsa, „még N fotó”, stb.). Alap: a téma kiemelő színe.</summary>
    public string? LinkColor { get; set; }

    // --- Szoba-lista ---
    /// <summary>A szoba nevének színe a szoba-listában. Alap: a téma címsor-színe.</summary>
    public string? RoomNameColor { get; set; }

    /// <summary>Az ár színe a szoba-listában. Alap: a téma elsődleges színe.</summary>
    public string? PriceColor { get; set; }

    /// <summary>A „Szoba kiválasztása” gomb háttérszíne. Alap: a téma elsődleges színe.</summary>
    public string? SelectRoomButtonColor { get; set; }

    /// <summary>A „Szoba kiválasztása” gomb szövegszíne. Alap: fehér.</summary>
    public string? SelectRoomButtonTextColor { get; set; }

    // --- Véglegesítés (popup) ---
    /// <summary>A foglalás véglegesítésekor felugró ablak háttere. Alap: fehér.</summary>
    public string? FinalizeModalBgColor { get; set; }

    /// <summary>A foglalás véglegesítésekor felugró ablak szövegének színe. Alap: a téma szövegszíne.</summary>
    public string? FinalizeModalTextColor { get; set; }

    // --- „A szállás alapadatai” (gyors adatsáv) ---
    /// <summary>A gyors adatsáv (ár ettől / be- és kijelentkezés / szobák / típus) hátterének színe.</summary>
    public string? QuickFactsBgColor { get; set; }

    /// <summary>A gyors adatsáv szövegének színe.</summary>
    public string? QuickFactsTextColor { get; set; }

    // --- Blokkok ki/be ---
    public bool ShowBreadcrumb { get; set; } = true;
    public bool ShowRating { get; set; } = true;
    public bool ShowShareButton { get; set; } = true;
    public bool ShowGallery { get; set; } = true;
    public bool ShowQuickFacts { get; set; } = true;
    public bool ShowDescription { get; set; } = true;
    public bool ShowAmenities { get; set; } = true;
    public bool ShowPolicies { get; set; } = true;
    public bool ShowReviews { get; set; } = true;
    public bool ShowContact { get; set; } = true;
    public bool ShowMap { get; set; } = true;

    /// <summary>A foglalási összesítő görgetéskor a képernyőn ragadjon-e.</summary>
    public bool StickySummary { get; set; } = true;

    /// <summary>A galéria egy sorának magassága képpontban (a galéria két sorból áll).</summary>
    public int GalleryRowHeight { get; set; } = 155;
}

public class BrandSettings
{
    public string Name { get; set; } = "ÚJ OLDAL";
    public string? Sub { get; set; }
}

public class MenuItem
{
    public string Label { get; set; } = "Menüpont";
    public string Href { get; set; } = "#";
    public List<MenuItem>? Children { get; set; }
}

public class FooterSettings
{
    public bool Visible { get; set; } = true;
    public string? Text { get; set; }
    public bool ShowMenu { get; set; } = true;
    public string? Copyright { get; set; }
}
