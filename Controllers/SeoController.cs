using System.Text;
using System.Xml.Linq;
using foglalas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace foglalas.Controllers;

/// <summary>
/// A partner-admin robots.txt-je és sitemap.xml-je.
///
/// Miért controller és nem statikus fájl: az indexelhető oldalak listája a PublicPages-ből
/// jön (ugyanaz a lista, ami a &lt;meta name="robots"&gt; értékét is eldönti a _Layoutban),
/// így a kettő nem tud szétcsúszni, és a sitemap magától frissül új publikus oldalnál.
/// A korábbi statikus wwwroot/robots.txt ezért törölve — a statikus fájl amúgy is
/// megelőzné az útvonalat, és elfedné ezt.
/// </summary>
public class SeoController : Controller
{
    private readonly AppOptions _app;

    public SeoController(IOptions<AppOptions> app) => _app = app.Value;

    [HttpGet("/robots.txt")]
    [ResponseCache(Duration = 3600)]
    public IActionResult Robots()
    {
        var baseUrl = BaseUrl();
        var sb = new StringBuilder();
        sb.AppendLine("# admin.szallaster.hu — a partner-adminfelület.");
        sb.AppendLine("# A bejelentkezés előtti (marketing) oldalak indexelhetők, mert ezekkel");
        sb.AppendLine("# keressük a szállásadó partnereket. A belépés mögötti felület nem.");
        sb.AppendLine("User-agent: *");
        sb.AppendLine("Allow: /");
        sb.AppendLine();
        // A bejelentkezés mögötti felület. A Disallow itt csak a bejárást spórolja meg:
        // ezek az útvonalak amúgy is a belépésre irányítanának át.
        foreach (var blocked in new[]
                 {
                     "/Dashboard/", "/Properties/", "/HostUnits/", "/Apartments/", "/Calendar/",
                     "/Rules/", "/Reports/", "/Editor/", "/Settings/", "/Subscription/",
                     "/Workspaces/", "/Admin/", "/Support/", "/StripeWebhook/",
                     "/Account/Login", "/Account/Logout"
                 })
            sb.AppendLine($"Disallow: {blocked}");

        sb.AppendLine();
        sb.AppendLine($"Sitemap: {baseUrl}/sitemap.xml");
        return Content(sb.ToString(), "text/plain; charset=utf-8");
    }

    [HttpGet("/sitemap.xml")]
    [ResponseCache(Duration = 3600)]
    public IActionResult Sitemap()
    {
        var baseUrl = BaseUrl();
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(ns + "urlset",
                PublicPages.All.Select(p => new XElement(ns + "url",
                    new XElement(ns + "loc", baseUrl + (p.Path == "/" ? "/" : p.Path)),
                    new XElement(ns + "lastmod", today),
                    new XElement(ns + "changefreq", p.Priority >= 0.9 ? "weekly" : "monthly"),
                    new XElement(ns + "priority", p.Priority.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture))))));

        return Content(doc.Declaration + Environment.NewLine + doc, "application/xml; charset=utf-8");
    }

    /// <summary>Az App:AdminBaseUrl az elsődleges (élesben proxy mögött a kérés hosztja
    /// félrevezető lehet), de ha üres, a kérésből építjük fel — így fejlesztéskor is működik.</summary>
    private string BaseUrl() =>
        !string.IsNullOrWhiteSpace(_app.AdminBaseUrl)
            ? _app.AdminBaseUrl.TrimEnd('/')
            : $"{Request.Scheme}://{Request.Host}";
}
