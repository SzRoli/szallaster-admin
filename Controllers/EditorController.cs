using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

[Authorize]
public class EditorController : Controller
{
    private readonly AppDbContext _db;
    private readonly PageHtmlBuilder _builder;
    private readonly SiteContentService _siteContent;
    private readonly CurrentWorkspaceService _workspace;
    private readonly IActivityLogger _log;
    private readonly IWebHostEnvironment _env;

    private static readonly Dictionary<string, string> AllowedImages = new()
    {
        [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png",
        [".webp"] = "image/webp", [".gif"] = "image/gif"
    };
    private const long MaxImageBytes = 5 * 1024 * 1024;

    public EditorController(AppDbContext db, PageHtmlBuilder builder, SiteContentService siteContent, CurrentWorkspaceService workspace, IActivityLogger log, IWebHostEnvironment env)
    {
        _db = db;
        _builder = builder;
        _siteContent = siteContent;
        _workspace = workspace;
        _log = log;
        _env = env;
    }

    // Szerkesztő felület: bal oldalt paraméterek, jobb oldalt élő preview. A design
    // (téma/fejléc-menü/lábléc) a partner KÖZÖS Site-jából jön — minden aloldal ugyanazt
    // szerkeszti/örökli, csak a szekciók (törzstartalom) oldal-specifikusak.
    [HttpGet]
    public async Task<IActionResult> Index(int id)
    {
        var page = await GetOwnedPageAsync(id);
        if (page is null) return NotFound();

        var workspaceId = await _workspace.GetIdAsync();
        var site = await _siteContent.GetOrCreateAsync(workspaceId);
        ViewBag.SiteJson = site.JsonModel;

        // A link-választóhoz: a partner többi oldala (a gombok/menüpontok ezekre mutathatnak),
        // és a partner vendéglink-azonosítója (ha van), hogy a linkek a szép URL-t kapják.
        ViewBag.PartnerSlug = await _db.Workspaces.Where(w => w.Id == workspaceId).Select(w => w.Slug).FirstOrDefaultAsync();
        ViewBag.PagesJson = System.Text.Json.JsonSerializer.Serialize(await _db.Pages
            .Where(p => p.WorkspaceId == workspaceId)
            .OrderBy(p => p.Title)
            .Select(p => new { title = p.Title, slug = p.Slug, isPublished = p.IsPublished })
            .ToListAsync());

        await _log.InfoAsync("EditorController.Index", "Open", $"Szerkesztő megnyitva: '{page.Title}' (#{page.Id}).");
        return View(page);
    }

    // Élő render: a szerkesztőben lévő (akár még nem mentett) modellből HTML.
    // Nem módosít semmit → nincs antiforgery, de auth + tulajdonlás kötelező.
    [HttpPost]
    public async Task<IActionResult> Render(int id, [FromBody] EditorStateDto content)
    {
        if (!await OwnsPageAsync(id)) return NotFound();
        var html = _builder.BuildDocument(content.Site, content.Page, includeAnimations: content.Site.Theme.Animations, editMode: true);
        return Content(html, "text/html");
    }

    // Mentés a DB JSON-modellekbe. A modellt a Site/PageContent-en átengedve normalizáljuk
    // (csak az ismert mezők maradnak) → az API nem "törhető meg" tetszőleges mezőkkel.
    // A design (Site) minden alkalommal együtt mentődik az oldal szekcióival — mivel ez a
    // partner KÖZÖS beállítása, egy itt végzett módosítás az összes aloldalra érvényes lesz.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int id, [FromBody] EditorStateDto content)
    {
        var page = await GetOwnedPageAsync(id);
        if (page is null) return NotFound();

        page.JsonModel = content.Page.ToJson();
        page.UpdatedAtUtc = DateTime.UtcNow;

        var workspaceId = await _workspace.GetIdAsync();
        var site = await _siteContent.GetOrCreateAsync(workspaceId);
        site.JsonModel = content.Site.ToJson();
        site.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        await _log.InfoAsync("EditorController.Save", "Update", $"Oldal mentve: '{page.Title}' (#{page.Id}).");
        return Json(new { ok = true, updatedAtUtc = page.UpdatedAtUtc });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(int id, bool publish)
    {
        var page = await GetOwnedPageAsync(id);
        if (page is null) return NotFound();

        page.IsPublished = publish;
        page.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _log.InfoAsync("EditorController.Publish", publish ? "Publish" : "Unpublish",
            $"Oldal {(publish ? "publikálva" : "visszavonva")}: '{page.Title}' (#{page.Id}).");
        return Json(new { ok = true, isPublished = page.IsPublished });
    }

    // Képfeltöltés: a partner saját mappájába menti, a publikus URL-t adja vissza.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxImageBytes + 1024)]
    public async Task<IActionResult> UploadImage(int id, IFormFile? file)
    {
        var workspaceId = await _workspace.GetIdAsync();
        if (!await OwnsPageAsync(id)) return NotFound();

        if (file is null || file.Length == 0)
            return BadRequest(new { error = "Nincs fájl." });
        if (file.Length > MaxImageBytes)
            return BadRequest(new { error = "A kép túl nagy (max 5 MB)." });

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedImages.TryGetValue(ext, out var expectedType) ||
            !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = "Csak kép tölthető fel (jpg, png, webp, gif)." });
        }

        var relDir = Path.Combine("uploads", $"w{workspaceId}");
        var absDir = Path.Combine(_env.WebRootPath, relDir);
        Directory.CreateDirectory(absDir);

        var name = $"{Guid.NewGuid():N}{ext}";
        var absPath = Path.Combine(absDir, name);
        await using (var stream = System.IO.File.Create(absPath))
        {
            await file.CopyToAsync(stream);
        }

        var url = "/" + relDir.Replace('\\', '/') + "/" + name;
        await _log.InfoAsync("EditorController.UploadImage", "Upload", $"Kép feltöltve: {url} ({file.Length} bájt).");
        return Json(new { url });
    }

    // Külön preview-oldal a 2. monitorra: teljes képernyős iframe + BroadcastChannel figyelő.
    [HttpGet]
    public async Task<IActionResult> Preview(int id)
    {
        var page = await GetOwnedPageAsync(id);
        if (page is null) return NotFound();
        var workspaceId = await _workspace.GetIdAsync();
        ViewBag.SiteJson = (await _siteContent.GetOrCreateAsync(workspaceId)).JsonModel;
        return View(page);
    }

    // ---------- Segéd ----------

    private async Task<Page?> GetOwnedPageAsync(int id)
    {
        var workspaceId = await _workspace.GetIdAsync();
        return await _db.Pages.FirstOrDefaultAsync(p => p.Id == id && p.WorkspaceId == workspaceId);
    }

    private async Task<bool> OwnsPageAsync(int id)
    {
        var workspaceId = await _workspace.GetIdAsync();
        return await _db.Pages.AnyAsync(p => p.Id == id && p.WorkspaceId == workspaceId);
    }
}

/// <summary>
/// A szerkesztő egy kérésben küldi a közös design-t (Site) és az adott oldal szekcióit
/// (Page) — a kliens ugyanabban a képernyőben szerkeszti mindkettőt.
/// </summary>
public class EditorStateDto
{
    public SiteContent Site { get; set; } = new();
    public PageContent Page { get; set; } = new();
}
