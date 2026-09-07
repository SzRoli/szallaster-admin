using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

[Authorize]
public partial class DashboardController : Controller
{
    private readonly AppDbContext _db;
    private readonly IActivityLogger _log;
    private readonly SiteContentService _siteContent;
    private readonly CurrentWorkspaceService _workspace;

    public DashboardController(AppDbContext db, IActivityLogger log, SiteContentService siteContent, CurrentWorkspaceService workspace)
    {
        _db = db;
        _log = log;
        _siteContent = siteContent;
        _workspace = workspace;
    }

    // Vezérlőpult: áttekintés (statisztikák, teendők, gyorsműveletek) — a jelenleg
    // kiválasztott munkaterületre.
    public async Task<IActionResult> Index(string range = "month")
    {
        var workspaceId = await _workspace.GetIdAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);

        var vm = new DashboardVm
        {
            WorkspaceId = workspaceId,
            WorkspaceSlug = await _db.Workspaces.Where(w => w.Id == workspaceId).Select(w => w.Slug).FirstOrDefaultAsync(),
            PageCount = await _db.Pages.CountAsync(p => p.WorkspaceId == workspaceId),
            PublishedPageCount = await _db.Pages.CountAsync(p => p.WorkspaceId == workspaceId && p.IsPublished),
            ApartmentCount = await _db.Apartments.CountAsync(a => a.WorkspaceId == workspaceId),
            PendingBookingCount = await _db.Bookings.CountAsync(b => b.WorkspaceId == workspaceId && b.Status == BookingStatus.Pending),
            UpcomingBookingCount = await _db.Bookings.CountAsync(b =>
                b.WorkspaceId == workspaceId && b.Status == BookingStatus.Confirmed && b.EndDate >= today),
            ReviewCount = await _db.Reviews.CountAsync(r => r.WorkspaceId == workspaceId),
            PendingBookings = await _db.Bookings
                .Where(b => b.WorkspaceId == workspaceId && b.Status == BookingStatus.Pending)
                .Include(b => b.Apartment)
                .OrderBy(b => b.StartDate)
                .Take(5)
                .ToListAsync(),
            UpcomingBookings = await _db.Bookings
                .Where(b => b.WorkspaceId == workspaceId && b.Status == BookingStatus.Confirmed && b.EndDate >= today)
                .Include(b => b.Apartment)
                .OrderBy(b => b.StartDate)
                .Take(5)
                .ToListAsync(),
            Stats = await BuildStatsAsync(workspaceId, range)
        };

        return View(vm);
    }

    /// <summary>A munkaterület saját vendéglinkjének azonosítója (domain/{slug}) — bármikor
    /// átírható, de nem ütközhet másik munkaterületével.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSlug(string? slug)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var workspace = await _db.Workspaces.FirstAsync(w => w.Id == workspaceId);

        if (string.IsNullOrWhiteSpace(slug))
        {
            workspace.Slug = null;
        }
        else
        {
            var normalized = Slugs.Normalize(slug);
            if (!Slugs.IsValid(normalized))
            {
                TempData["SlugError"] = "Ez az azonosító nem használható (foglalt szó, vagy túl rövid).";
                return RedirectToAction(nameof(Index));
            }
            if (await _db.Workspaces.AnyAsync(w => w.Id != workspaceId && w.Slug == normalized))
            {
                TempData["SlugError"] = $"Ezt az azonosítót ('{normalized}') már használja egy másik munkaterület.";
                return RedirectToAction(nameof(Index));
            }
            workspace.Slug = normalized;
        }

        await _db.SaveChangesAsync();
        await _log.InfoAsync("DashboardController.SaveSlug", "Update", $"Vendéglink azonosító: '{workspace.Slug ?? "-"}'.");
        TempData["Message"] = "Vendéglink elmentve.";
        return RedirectToAction(nameof(Index));
    }

    // A partnereknek CSAK a jelenlegi munkaterületük oldalait szabad látniuk/módosítaniuk.
    // Ezért minden lekérdezés WorkspaceId-re szűr — így az API nem "törhető meg"
    // paraméter-átírással (más munkaterület oldala nem érhető el).
    public async Task<IActionResult> Pages()
    {
        var workspaceId = await _workspace.GetIdAsync();

        ViewBag.WorkspaceId = workspaceId;
        ViewBag.WorkspaceSlug = await _db.Workspaces.Where(w => w.Id == workspaceId).Select(w => w.Slug).FirstOrDefaultAsync();

        var pages = await _db.Pages
            .Where(p => p.WorkspaceId == workspaceId)
            .OrderByDescending(p => p.UpdatedAtUtc)
            .ToListAsync();

        await _log.InfoAsync("DashboardController.Pages", "Open", $"Weboldalaim megnyitva ({pages.Count} oldal).");
        return View(pages);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string title)
    {
        var workspaceId = await _workspace.GetIdAsync();

        if (string.IsNullOrWhiteSpace(title))
        {
            TempData["Error"] = "Adj meg egy oldal címet.";
            return RedirectToAction(nameof(Pages));
        }

        title = title.Trim();
        var slug = await MakeUniqueSlugAsync(workspaceId, Slugify(title));
        var workspaceSlug = await _db.Workspaces.Where(w => w.Id == workspaceId).Select(w => w.Slug).FirstOrDefaultAsync();

        // Az első oldal létrehozásakor jön létre a munkaterület közös design-sora is (téma,
        // fejléc-menü, lábléc) — ezt örökli majd minden további aloldal is.
        await _siteContent.GetOrCreateAsync(workspaceId);

        var content = PageContent.CreateDefault(workspaceId, workspaceSlug);

        var page = new Page
        {
            WorkspaceId = workspaceId,
            Title = title,
            Slug = slug,
            JsonModel = content.ToJson(),
            IsPublished = false,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        _db.Pages.Add(page);
        await _db.SaveChangesAsync();

        await _log.InfoAsync("DashboardController.Create", "Create", $"Új oldal létrehozva: '{title}' (slug: {slug}, #{page.Id}).");

        // Rögtön a szerkesztőbe visszük.
        return RedirectToAction("Index", "Editor", new { id = page.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var workspaceId = await _workspace.GetIdAsync();

        // Fontos: WorkspaceId-re is szűrünk, hogy más munkaterület oldalát ne lehessen törölni.
        var page = await _db.Pages.FirstOrDefaultAsync(p => p.Id == id && p.WorkspaceId == workspaceId);
        if (page is null)
            return NotFound();

        _db.Pages.Remove(page);
        await _db.SaveChangesAsync();

        await _log.InfoAsync("DashboardController.Delete", "Delete", $"Oldal törölve: '{page.Title}' (#{page.Id}).");
        TempData["Message"] = $"Oldal törölve: {page.Title}.";
        return RedirectToAction(nameof(Pages));
    }

    // ---------- Segéd ----------

    private static string Slugify(string input)
    {
        var s = Slugs.Normalize(input);
        return string.IsNullOrEmpty(s) ? "oldal" : s;
    }

    private async Task<string> MakeUniqueSlugAsync(int workspaceId, string baseSlug)
    {
        var slug = baseSlug;
        var i = 2;
        while (await _db.Pages.AnyAsync(p => p.WorkspaceId == workspaceId && p.Slug == slug))
        {
            slug = $"{baseSlug}-{i++}";
        }
        return slug;
    }
}
