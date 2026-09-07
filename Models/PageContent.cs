using System.Text.Json;
using System.Text.Json.Serialization;
using foglalas.Services;

namespace foglalas.Models;

/// <summary>
/// Egy oldal SAJÁT tartalma: csak a szekciók (törzs). A design (téma, márka, fejléc-menü,
/// lábléc) partnerenként KÖZÖS és a Site.JsonModel-ben él (lásd SiteContent) — így minden
/// aloldal ugyanazt a témát/menüt/láblécet örökli, nem kell minden oldalba újra beállítani.
/// JSON-ként a Page.JsonModel mezőben tárolódik; a szerkesztő ezt írja, a publikus render
/// ezt olvassa (a SiteContent-tel összefésülve, lásd PageHtmlBuilder).
/// </summary>
public class PageContent
{
    /// <summary>A sorok/szekciók sorrendben — a builder ezeket húzza be és rendezi át.</summary>
    public List<Section> Sections { get; set; } = new();

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public string ToJson() => JsonSerializer.Serialize(this, JsonOpts);

    public static PageContent FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new PageContent();
        try
        {
            return JsonSerializer.Deserialize<PageContent>(json, JsonOpts) ?? new PageContent();
        }
        catch
        {
            return new PageContent();
        }
    }

    /// <summary>Új oldal kezdő tartalma, hogy a szerkesztő ne üresen induljon.</summary>
    public static PageContent CreateDefault(int partnerId, string? partnerSlug = null)
    {
        // A foglalási rendszer publikus oldala — a FOGLALÁS gombok ide visznek, így az új
        // oldalon azonnal működik a foglalás (nem üres #horgony).
        var bookingUrl = Slugs.BookingUrl(partnerId, partnerSlug);
        return new PageContent
        {
            Sections = new List<Section>
            {
                Section.Create("hero", new
                {
                    title = "Üdvözlünk!",
                    subtitle = "Írd át ezt a szöveget a bal oldali szerkesztőben.",
                    imageUrl = "",
                    buttons = new[] { new { label = "FOGLALÁS", href = bookingUrl } }
                }),
                Section.Create("richText", new
                {
                    heading = "Rólunk",
                    html = "<p>Ide írhatod a bemutatkozó szöveget. Támogatja a HTML formázást.</p>"
                }),
                Section.Create("imageText", new
                {
                    heading = "A szálláshelyünk",
                    html = "<p>Kényelmes szállás gyönyörű környezetben.</p>",
                    imageUrl = "",
                    imageSide = "right"
                }),
                Section.Create("gallery", new
                {
                    heading = "Galéria",
                    intro = "Nézd meg a képeinket.",
                    images = new[] { new { url = "" }, new { url = "" }, new { url = "" } }
                }),
                Section.Create("band", new
                {
                    text = "Várunk szeretettel!",
                    ctaLabel = "FOGLALÁS",
                    ctaHref = bookingUrl
                }),
            }
        };
    }
}

/// <summary>
/// Egy sor/szekció a builderben. A Type mondja meg a widget fajtáját
/// (hero, richText, imageText, gallery, band, ...), a Data pedig a típus-specifikus
/// mezőket tartja — így akárhány új widget-típus hozzávehető séma-változtatás nélkül.
/// </summary>
public class Section
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Type { get; set; } = "richText";
    public bool Visible { get; set; } = true;
    public string? Anim { get; set; } = "up";

    /// <summary>Típus-specifikus tartalom szabad JSON-ként (heading, html, képek, elemlisták...).</summary>
    public JsonElement? Data { get; set; }

    public static Section Create(string type, object data) => new()
    {
        Type = type,
        Data = JsonSerializer.SerializeToElement(data, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        })
    };
}
