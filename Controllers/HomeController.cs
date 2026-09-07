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
