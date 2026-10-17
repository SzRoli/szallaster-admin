using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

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
    private readonly IConfiguration _config;
    private readonly AppOptions _appOptions;

    private static readonly Dictionary<string, string> AllowedImages = new()
    {
        [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png",
        [".webp"] = "image/webp", [".gif"] = "image/gif"
    };
    private const long MaxImageBytes = 5 * 1024 * 1024;

    public EditorController(AppDbContext db, PageHtmlBuilder builder, SiteContentService siteContent, CurrentWorkspaceService workspace, IActivityLogger log, IWebHostEnvironment env, IConfiguration config, IOptions<AppOptions> appOptions)
    {
        _db = db;
        _builder = builder;
        _siteContent = siteContent;
        _workspace = workspace;
        _log = log;
        _env = env;
        _config = config;
        _appOptions = appOptions.Value;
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
        // A publikus portál (szallaster.hu) címe: az oldal itt szerkeszthető, de éles állapotban
        // NEM ezen az admin domainen (admin.szallaster.hu), hanem a publikus (foglalas) projekten
        // jelenik meg — az "Élő oldal" / publikálás utáni megnyitás ezért abszolút URL-t kell,
        // hogy kapjon, különben a relatív útvonal tévesen az admin domainre navigálna.
        ViewBag.PublicBaseUrl = (_appOptions.BaseUrl ?? "").TrimEnd('/');
        // Az AI-os szerkesztés gombja csak admin-módban jelenik meg (a végpont is ellenőrzi).
        ViewBag.AiEdit = User.IsAdminMode() && HttpContext.RequestServices
            .GetRequiredService<foglalas.Services.Ai.AiPageEditService>().Enabled;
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

    /// <summary>
    /// AI-os szerkesztés — KIZÁRÓLAG admin-módban (admin saját fiókja, vagy partner nevében
    /// belépett admin); partner nem hívhatja. Nem ment: az átírt állapotot a szerkesztő tölti
    /// be, a mentés/publikálás a szokásos gombokkal történik. Használata nem korlátozott.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AiEdit(int id, [FromBody] AiEditRequestDto request,
        [FromServices] foglalas.Services.Ai.AiPageEditService ai)
    {
        if (!User.IsAdminMode()) return Forbid();
        var page = await GetOwnedPageAsync(id);
        if (page is null) return NotFound();
        if (string.IsNullOrWhiteSpace(request?.Instruction))
            return BadRequest(new { error = "Írd le, mit változtasson az AI." });

        var workspaceId = await _workspace.GetIdAsync();
        try
        {
            var result = await ai.EditAsync(workspaceId, page, request.State.Site, request.State.Page,
                request.Instruction, HttpContext.RequestAborted);
            await _log.InfoAsync("EditorController.AiEdit", "AiEdit",
                $"AI-os oldalszerkesztés: '{page.Title}' (#{page.Id}) — {result.Summary}");
            return Json(new { site = result.Site, page = result.Page, summary = result.Summary },
                new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
                    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
                });
        }
        catch (foglalas.Services.Ai.AiEmailException ex)
        {
            return StatusCode(422, new { error = ex.Message });
        }
        catch (Exception ex)
        {
            await _log.ErrorAsync("EditorController.AiEdit", "AiFailed", "Az AI-os oldalszerkesztés sikertelen.", ex);
            return StatusCode(500, new { error = "Az AI most nem elérhető. Próbáld meg pár perc múlva." });
        }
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

        // A fájl a publikus (foglalas) projekttel KÖZÖS uploads mappába kerül (Uploads:RootPath),
        // mert az oldal éles állapotban NEM ezen az admin domainen jelenik meg, hanem a publikus
        // oldalon — ha csak a saját (admin) wwwroot-unkba mentenénk, a publikus oldal 404-et adna
        // a képre. Lásd SettingsController.UploadEmailImage, ugyanez a minta.
        var uploadsRoot = _config["Uploads:RootPath"];
        if (string.IsNullOrWhiteSpace(uploadsRoot))
            uploadsRoot = Path.Combine(_env.WebRootPath, "uploads");

        var relDir = $"w{workspaceId}";
        var absDir = Path.Combine(uploadsRoot, relDir);
        Directory.CreateDirectory(absDir);

        var name = $"{Guid.NewGuid():N}{ext}";
        var absPath = Path.Combine(absDir, name);
        await using (var stream = System.IO.File.Create(absPath))
        {
            await file.CopyToAsync(stream);
        }

        var url = "/uploads/" + relDir + "/" + name;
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

/// <summary>Az AI-os szerkesztés kérése: az utasítás + a szerkesztő aktuális (akár még nem mentett) állapota.</summary>
public class AiEditRequestDto
{
    public string Instruction { get; set; } = string.Empty;
    public EditorStateDto State { get; set; } = new();
}
