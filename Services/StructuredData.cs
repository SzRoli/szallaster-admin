using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace foglalas.Services;

/// <summary>
/// JSON-LD strukturált adat előállítása a keresőnek (schema.org).
///
/// Miért Dictionary és nem névtelen típus: a séma "@"-tal kezdődő kulcsokat vár
/// (@context, @type), ilyen tulajdonságnév C#-ban nem írható le. Az encoder megtartja
/// az ékezeteket (különben \uXXXX szemét lenne a forrásban), de a &lt; és &gt; jeleket
/// escape-eli, hogy a JSON semmiképp ne tudjon kitörni a &lt;script&gt; blokkból.
/// </summary>
public static class StructuredData
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    /// <summary>FAQPage: a Google a találat alatt kibontható kérdés-válasz párokat mutathat.</summary>
    public static string FaqPage(params (string Question, string Answer)[] items) =>
        JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "FAQPage",
            ["mainEntity"] = items.Select(i => new Dictionary<string, object>
            {
                ["@type"] = "Question",
                ["name"] = i.Question,
                ["acceptedAnswer"] = new Dictionary<string, object>
                {
                    ["@type"] = "Answer",
                    ["text"] = i.Answer
                }
            }).ToList()
        }, Options);

    /// <summary>SoftwareApplication: megmondja a keresőnek, hogy ez egy webes alkalmazás,
    /// és mennyibe kerül. A díjmentes belépési pontot külön kiemeljük, mert a "0 Ft"
    /// gyakran megjelenik a találat mellett.</summary>
    public static string SoftwareApplication(string name, string description, string url) =>
        JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "SoftwareApplication",
            ["name"] = name,
            ["description"] = description,
            ["url"] = url,
            ["applicationCategory"] = "BusinessApplication",
            ["operatingSystem"] = "Web",
            ["inLanguage"] = "hu",
            ["offers"] = new Dictionary<string, object>
            {
                ["@type"] = "Offer",
                ["price"] = "0",
                ["priceCurrency"] = "HUF",
                ["description"] = "Alap csomag: havidíj nélkül, 3% jutalékkal a foglalások után."
            }
        }, Options);
}
