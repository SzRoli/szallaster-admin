using System.Diagnostics;
using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>
/// A partner-admin publikus (bejelentkezés előtti) felülete: ezekkel az oldalakkal keressük
/// a szállásadó partnereket, ezért ezek — és csak ezek — indexelhetők. A lista és a hozzájuk
/// tartozó cím/meta leírás a PublicPages-ben van, hogy a sitemap és a robots meta ugyanabból
/// az egy forrásból dolgozzon.
/// </summary>
public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db) => _db = db;

    /// <summary>A gyökér: belépve a vezérlőpult, kijelentkezve a marketing kezdőlap.
    /// A Googlebot mindig kijelentkezve jár, tehát mindig a kezdőlapot látja.</summary>
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Dashboard");

        return PublicView("/");
    }

    public IActionResult Funkciok() => PublicView("/funkciok");

    public async Task<IActionResult> Arak()
    {
        // A csomagok az adatbázisból jönnek, nem a nézetbe égetve — így az ár és a jutalék
        // itt is együtt változik az Előfizetés oldallal (lásd a 3%-os Alap csomagot).
        var plans = await _db.SubscriptionPlans
            .AsNoTracking()
            .OrderBy(p => p.SortOrder)
            .ToListAsync();

        return PublicView("/arak", plans);
    }

    /// <summary>
    /// Hirdetési landing oldal (/foglalasi-oldal) — a fizetett (Facebook, Instagram, TikTok)
    /// forgalom célpontja a kezdőlap helyett ("Célpontcsere-módszer", lásd reklam/HIRDETES-UTMUTATO.md).
    /// Szándékosan NINCS a PublicPages-ben: így noindex, nem kerül a sitemapbe, és nem
    /// versenyez a kezdőlappal a keresőben. Egy ajánlat, egy gomb, menü nélkül.
    /// </summary>
    public IActionResult FoglalasiOldal()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Dashboard");

        ViewData["Title"] = "Saját foglalható szállásoldal egy délután alatt, 0 Ft havidíjjal";
        ViewData["Description"] = "Saját, online foglalható szállásoldal, foglalási naptár és automatikus vendéglevelek. 0 Ft havidíj, bankkártya és hűségidő nélkül — csak megvalósult foglalás után 3% jutalék.";
        ViewData["LandingMinimal"] = true;
        return View();
    }

    public IActionResult Privacy() => PublicView("/Home/Privacy");

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    /// <summary>Beállítja a PublicPages-ből a &lt;title&gt;-t és a meta leírást, majd
    /// megjeleníti a nézetet. Az akció neve adja a nézet nevét, mint egyébként.</summary>
    private IActionResult PublicView(string path, object? model = null)
    {
        var page = PublicPages.Find(path);
        if (page is not null)
        {
            ViewData["Title"] = page.Title;
            ViewData["Description"] = page.MetaDescription;
        }

        return model is null ? View() : View(model);
    }
}
