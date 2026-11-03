using System.Security.Claims;
using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using foglalas.Services.Ai;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace foglalas.Controllers;

/// <summary>
/// Munkaterület-beállítások: értékelési felület (ki/be + szempontok),
/// email-sablonok szerkesztése.
/// </summary>
[Authorize]
public class SettingsController : Controller
{
    private readonly AppDbContext _db;
    private readonly IActivityLogger _log;
    private readonly CurrentWorkspaceService _workspace;

    public SettingsController(AppDbContext db, IActivityLogger log, CurrentWorkspaceService workspace)
    {
        _db = db;
        _log = log;
        _workspace = workspace;
    }

    public async Task<IActionResult> Index([FromServices] StripeConnectService connect)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var workspace = await _db.Workspaces.FirstAsync(w => w.Id == workspaceId);
        // Amíg a Stripe-fiók nem aktív, minden megnyitáskor rákérdezünk — így a később
        // befejezett regisztráció webhook nélkül is átvezetődik.
        if (!workspace.StripeChargesEnabled && !string.IsNullOrWhiteSpace(workspace.StripeAccountId))
        {
            try { await connect.RefreshAsync(workspace); }
            catch (Stripe.StripeException ex)
            {
                await _log.ErrorAsync("SettingsController.Index", "StripeError", "A Stripe-fiók állapota nem kérhető le.", ex);
            }
        }
        ViewBag.Criteria = await _db.ReviewCriteria
            .Where(c => c.WorkspaceId == workspaceId)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Id)
            .ToListAsync();

        return View(workspace);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveGeneral(bool reviewsEnabled)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var workspace = await _db.Workspaces.FirstAsync(w => w.Id == workspaceId);
        workspace.ReviewsEnabled = reviewsEnabled;
        await _db.SaveChangesAsync();

        await _log.InfoAsync("SettingsController.SaveGeneral", "Update",
            $"Beállítások mentve (értékelés: {(reviewsEnabled ? "be" : "ki")}).");
        TempData["Message"] = "Beállítások elmentve.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Online fizetés: Stripe Connect összekötés ----------

    /// <summary>Stripe-fiók összekötése: fiók létrehozása (ha még nincs) és átirányítás a Stripe regisztrációjára.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> StripeConnect([FromServices] StripeConnectService connect) => RedirectToOnboardingAsync(connect);

    /// <summary>A Stripe ide küldi vissza a partnert, ha a regisztrációs link lejárt — új linket kérünk.</summary>
    [HttpGet]
    public Task<IActionResult> StripeOnboarding([FromServices] StripeConnectService connect) => RedirectToOnboardingAsync(connect);

    private async Task<IActionResult> RedirectToOnboardingAsync(StripeConnectService connect)
    {
        if (!connect.IsConfigured)
        {
            TempData["Error"] = "A Stripe nincs beállítva a rendszerben.";
            return RedirectToAction(nameof(Index));
        }
        var workspaceId = await _workspace.GetIdAsync();
        var workspace = await _db.Workspaces.FirstAsync(w => w.Id == workspaceId);
        var email = await _db.Partners.Where(p => p.Id == workspace.PartnerId).Select(p => p.Email).FirstOrDefaultAsync();
        try
        {
            var url = await connect.OnboardingUrlAsync(workspace, email, $"{Request.Scheme}://{Request.Host}");
            await _log.InfoAsync("SettingsController.StripeConnect", "Onboarding", $"Stripe összekötés indítva ({workspace.StripeAccountId}).");
            return Redirect(url);
        }
        catch (Stripe.StripeException ex)
        {
            await _log.ErrorAsync("SettingsController.StripeConnect", "StripeError", "A Stripe összekötés nem indítható.", ex);
            TempData["Error"] = "A Stripe összekötés most nem indítható: " + ex.StripeError?.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>Visszatérés a Stripe regisztrációból — a fiók állapotát rögtön lekérjük.</summary>
    [HttpGet]
    public async Task<IActionResult> StripeReturn([FromServices] StripeConnectService connect)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var workspace = await _db.Workspaces.FirstAsync(w => w.Id == workspaceId);
        try
        {
            await connect.RefreshAsync(workspace);
        }
        catch (Stripe.StripeException ex)
        {
            await _log.ErrorAsync("SettingsController.StripeReturn", "StripeError", "A Stripe-fiók állapota nem kérhető le.", ex);
        }
        TempData[workspace.StripeChargesEnabled ? "Message" : "Error"] = workspace.StripeChargesEnabled
            ? "A Stripe-fiókod összekötve — mostantól bekapcsolhatod a kártyás foglalást a szállásaidnál (Feltételek lépés)."
            : "A Stripe regisztráció még nem teljes. Folytasd a „Stripe összekötése” gombbal — amíg nincs kész, a kártyás foglalás nem kapcsolható be.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// A Stripe-kapcsolat bontása: a munkaterület elfelejti az összekötött fiókot, a kártyás
    /// fizetés kikapcsol (a portál csak jóváhagyásos foglalást kínál). A Stripe-fiók a Stripe-nál
    /// megmarad; egy újabb „Stripe összekötése” új fiókot hoz létre. A már kifizetett foglalások
    /// visszatérítése továbbra is működik, mert a fiók azonosítója a fizetés-sorban is el van mentve.
    /// Amíg vendég fizetés közben van (AwaitingPayment, élő foglalási idővel), a bontás tiltott.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StripeDisconnect()
    {
        var workspaceId = await _workspace.GetIdAsync();
        var workspace = await _db.Workspaces.FirstAsync(w => w.Id == workspaceId);
        if (string.IsNullOrWhiteSpace(workspace.StripeAccountId))
            return RedirectToAction(nameof(Index));

        var now = DateTime.UtcNow;
        var paymentsInProgress = await _db.Bookings.AnyAsync(b => b.WorkspaceId == workspaceId
            && b.Status == BookingStatus.AwaitingPayment
            && (b.HoldExpiresAtUtc == null || b.HoldExpiresAtUtc > now));
        if (paymentsInProgress)
        {
            TempData["Error"] = "Most éppen egy vendég kártyás fizetése van folyamatban. Várd meg, amíg befejeződik vagy lejár, és utána bontsd a kapcsolatot.";
            return RedirectToAction(nameof(Index));
        }

        var oldAccount = workspace.StripeAccountId;
        workspace.StripeAccountId = null;
        workspace.StripeChargesEnabled = false;
        workspace.StripeDetailsSubmitted = false;
        await _db.SaveChangesAsync();

        await _log.InfoAsync("SettingsController.StripeDisconnect", "Disconnect",
            $"Stripe-kapcsolat bontva ({oldAccount}).");
        TempData["Message"] = "A Stripe-kapcsolat megszűnt — a vendégek mostantól csak jóváhagyásos foglalást küldhetnek. A „Stripe összekötése” gombbal új (vagy másik) fiókot köthetsz be.";
        return RedirectToAction(nameof(Index));
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCriterion(string name)
    {
        var workspaceId = await _workspace.GetIdAsync();

        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Adj nevet az értékelési szempontnak.";
        }
        else
        {
            var maxOrder = await _db.ReviewCriteria
                .Where(c => c.WorkspaceId == workspaceId)
                .MaxAsync(c => (int?)c.SortOrder) ?? 0;
            _db.ReviewCriteria.Add(new ReviewCriterion { WorkspaceId = workspaceId, Name = name.Trim(), SortOrder = maxOrder + 1 });
            await _db.SaveChangesAsync();
            await _log.InfoAsync("SettingsController.AddCriterion", "Create", $"Új értékelési szempont: {name.Trim()}.");
            TempData["Message"] = $"Szempont felvéve: {name.Trim()}.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCriterion(int id)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var criterion = await _db.ReviewCriteria.FirstOrDefaultAsync(c => c.Id == id && c.WorkspaceId == workspaceId);
        if (criterion is null) return NotFound();

        // Ha már érkezett rá pontszám, csak inaktiváljuk, hogy a régi értékelések megmaradjanak.
        var hasScores = await _db.ReviewScores.AnyAsync(s => s.CriterionId == id);
        if (hasScores)
        {
            criterion.IsActive = false;
            TempData["Message"] = $"A(z) „{criterion.Name}” szempont inaktiválva (a korábbi értékelések megmaradnak).";
        }
        else
        {
            _db.ReviewCriteria.Remove(criterion);
            TempData["Message"] = $"Szempont törölve: {criterion.Name}.";
        }
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActivateCriterion(int id)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var criterion = await _db.ReviewCriteria.FirstOrDefaultAsync(c => c.Id == id && c.WorkspaceId == workspaceId);
        if (criterion is null) return NotFound();

        criterion.IsActive = true;
        await _db.SaveChangesAsync();
        TempData["Message"] = $"Szempont újra aktív: {criterion.Name}.";
        return RedirectToAction(nameof(Index));
    }

    // ==================== Email sablonok ====================

    public async Task<IActionResult> Emails()
    {
        var workspaceId = await _workspace.GetIdAsync();
        ViewBag.Custom = await _db.EmailTemplates
            .Where(t => t.WorkspaceId == workspaceId)
            .ToDictionaryAsync(t => t.Type);
        return View();
    }

    public async Task<IActionResult> EmailEdit(EmailTemplateType type, [FromServices] IOptions<AppOptions> app)
    {
        var workspaceId = await _workspace.GetIdAsync();
        ViewBag.WorkspaceName = await _db.Workspaces.Where(w => w.Id == workspaceId).Select(w => w.Name).FirstOrDefaultAsync();
        ViewBag.TestEmailAddress = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name;
        ViewBag.OwnLinks = await OwnLinksAsync(workspaceId, app.Value);

        var template = await _db.EmailTemplates
            .FirstOrDefaultAsync(t => t.WorkspaceId == workspaceId && t.Type == type);

        if (template is null)
        {
            // Az alap-sablonból indulunk, hogy legyen mit testre szabni.
            var (subject, body) = BookingMailer.DefaultTemplate(type);
            template = new EmailTemplate { Type = type, Subject = subject, HtmlBody = body };
        }

        return View(template);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveEmail(EmailTemplateType type, string subject, string htmlBody)
    {
        var workspaceId = await _workspace.GetIdAsync();

        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(htmlBody))
        {
            TempData["Error"] = "A tárgy és a törzs nem lehet üres.";
            return RedirectToAction(nameof(EmailEdit), new { type });
        }

        var template = await _db.EmailTemplates
            .FirstOrDefaultAsync(t => t.WorkspaceId == workspaceId && t.Type == type);
        if (template is null)
        {
            template = new EmailTemplate { WorkspaceId = workspaceId, Type = type };
            _db.EmailTemplates.Add(template);
        }

        template.Subject = subject.Trim();
        template.HtmlBody = htmlBody;
        template.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _log.InfoAsync("SettingsController.SaveEmail", "Update", $"Email sablon mentve: {Labels.Of(type)}.");
        TempData["Message"] = $"Email sablon elmentve: {Labels.Of(type)}.";
        return RedirectToAction(nameof(Emails));
    }

    /// <summary>
    /// A partner saját, publikus linkjei a levél gombjaihoz/linkjeihez: a foglalási oldal és a
    /// saját szerkesztett oldalak (rólunk, kapcsolat…). Abszolút URL-t adunk, mert a levélben
    /// relatív link nem működne.
    /// </summary>
    private async Task<List<EmailLinkVm>> OwnLinksAsync(int workspaceId, AppOptions app)
    {
        var baseUrl = (app.BaseUrl ?? "").TrimEnd('/');
        var slug = await _db.Workspaces.Where(w => w.Id == workspaceId).Select(w => w.Slug).FirstOrDefaultAsync();

        var links = new List<EmailLinkVm>
        {
            new("Szállásaim (foglalási oldal)", baseUrl + Slugs.BookingUrl(workspaceId, slug), true)
        };

        var pages = await _db.Pages.AsNoTracking()
            .Where(p => p.WorkspaceId == workspaceId)
            .OrderByDescending(p => p.IsPublished).ThenBy(p => p.Title)
            .Select(p => new { p.Title, p.Slug, p.IsPublished })
            .ToListAsync();

        foreach (var page in pages)
        {
            var label = page.IsPublished ? page.Title : page.Title + " (nincs publikálva)";
            links.Add(new EmailLinkVm(label, baseUrl + Slugs.PageUrl(workspaceId, slug, page.Slug), page.IsPublished));
        }

        return links;
    }

    /// <summary>
    /// A szerkesztőben látható előnézet: UGYANAZZAL a behelyettesítéssel készül, mint az éles
    /// levél (BookingMailer.Render), csak minta-adatokkal — így nem térhet el attól, amit a
    /// vendég kapna. A HTML-t iframe-be tesszük ki, ezért nem tisztítjuk: a partner a saját
    /// sablonját nézi vissza, más felhasználóhoz nem jut el.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EmailPreview(EmailTemplateType type, string subject, string htmlBody)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var workspaceName = await _db.Workspaces.Where(w => w.Id == workspaceId).Select(w => w.Name).FirstOrDefaultAsync();

        var values = BookingMailer.SampleValues(type, workspaceName);
        return Ok(new
        {
            subject = BookingMailer.Render(subject ?? "", values),
            html = BookingMailer.Render(htmlBody ?? "", values)
        });
    }

    /// <summary>Az AI-os sablon-tervező állapota: be van-e kapcsolva, és mennyi a mai keret.</summary>
    [HttpGet]
    public async Task<IActionResult> AiEmailStatus([FromServices] AiEmailTemplateService ai)
    {
        var partnerId = User.GetPartnerId()!.Value;
        return Ok(new
        {
            enabled = ai.Enabled,
            limit = ai.DailyLimit,
            remaining = ai.Enabled ? await ai.RemainingTodayAsync(partnerId) : 0
        });
    }

    /// <summary>
    /// Email-sablon generálása AI-val a partner leírásából (a partner oldalának színeivel és a
    /// rendszer jelölőivel). Nem ment: a szerkesztőbe tölti be, a partner ellenőrzi és menti.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AiGenerateEmail(EmailTemplateType type, string? description, bool reworkCurrent,
        string? subject, string? htmlBody, [FromServices] AiEmailTemplateService ai)
    {
        if (!Enum.IsDefined(type)) return BadRequest(new { error = "Ismeretlen sablontípus." });
        if (string.IsNullOrWhiteSpace(description) && !reworkCurrent)
            return BadRequest(new { error = "Írd le, milyen legyen a levél." });

        var partnerId = User.GetPartnerId()!.Value;
        var workspaceId = await _workspace.GetIdAsync();

        try
        {
            var draft = await ai.GenerateAsync(partnerId, workspaceId, type, description ?? "",
                reworkCurrent ? subject : null, reworkCurrent ? htmlBody : null, HttpContext.RequestAborted);
            await _log.InfoAsync("SettingsController.AiGenerateEmail", "Generate",
                $"AI email-sablon generálva ({Labels.Of(type)}), mai keretből maradt: {draft.RemainingToday}.");
            return Ok(new { subject = draft.Subject, html = draft.Html, warnings = draft.Warnings, remaining = draft.RemainingToday });
        }
        catch (AiLimitReachedException ex)
        {
            return StatusCode(429, new { error = ex.Message, remaining = 0 });
        }
        catch (Exception ex)
        {
            await _log.ErrorAsync("SettingsController.AiGenerateEmail", "AiFailed", "Az AI email-sablon generálás sikertelen.", ex);
            return StatusCode(500, new
            {
                error = ex is AiEmailException ? ex.Message : "Az AI most nem elérhető. Próbáld meg pár perc múlva.",
                remaining = await ai.RemainingTodayAsync(partnerId)
            });
        }
    }

    /// <summary>Teszt levél kiküldése a bejelentkezett partner saját email címére, minta-adatokkal.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendTestEmail(EmailTemplateType type, string subject, string htmlBody,
        [FromServices] IEmailSender sender)
    {
        var to = User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(to))
            return BadRequest(new { error = "Nincs email cím a fiókodhoz — a teszt levelet nem tudjuk kiküldeni." });

        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(htmlBody))
            return BadRequest(new { error = "A tárgy és a törzs nem lehet üres." });

        var workspaceId = await _workspace.GetIdAsync();
        var workspaceName = await _db.Workspaces.Where(w => w.Id == workspaceId).Select(w => w.Name).FirstOrDefaultAsync();
        var values = BookingMailer.SampleValues(type, workspaceName);

        // A "[TESZT]" előtag jelzi a postafiókban, hogy ez nem valódi foglalás.
        await sender.SendAsync(to, "[TESZT] " + BookingMailer.Render(subject, values), BookingMailer.Render(htmlBody, values));
        await _log.InfoAsync("SettingsController.SendTestEmail", "Send", $"Teszt email kiküldve ({Labels.Of(type)}) → {to}.");

        return Ok(new { ok = true, to });
    }

    /// <summary>
    /// Kép feltöltése a levélbe (fogd-és-vidd vagy fájlválasztó). A fájl a publikus oldallal
    /// KÖZÖS uploads mappába kerül (Uploads:RootPath), és abszolút URL-t adunk vissza — a
    /// levelezőprogram csak így éri el a képet a címzettnél.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadEmailImage(IFormFile? file,
        [FromServices] IWebHostEnvironment env,
        [FromServices] IConfiguration config,
        [FromServices] IOptions<AppOptions> app)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "Nincs kiválasztott fájl." });
        if (file.Length > 5 * 1024 * 1024)
            return BadRequest(new { error = "A kép túl nagy (legfeljebb 5 MB lehet)." });

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedImageExtensions.Contains(ext) || !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "Csak kép tölthető fel (jpg, png, webp, gif)." });

        var workspaceId = await _workspace.GetIdAsync();

        // A közös mappa a publikus oldal wwwroot/uploads könyvtára — onnan szolgálja ki mindkét app.
        var uploadsRoot = config["Uploads:RootPath"];
        if (string.IsNullOrWhiteSpace(uploadsRoot))
            uploadsRoot = Path.Combine(env.WebRootPath, "uploads");

        var relative = $"emails/w{workspaceId}";
        var folder = Path.Combine(uploadsRoot, relative.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(folder);

        var name = $"{Guid.NewGuid():N}{ext}";
        await using (var stream = System.IO.File.Create(Path.Combine(folder, name)))
        {
            await file.CopyToAsync(stream);
        }

        // A levélben abszolút URL kell: a publikus portál címéről (App:BaseUrl) szolgáljuk ki.
        var baseUrl = (app.Value.BaseUrl ?? "").TrimEnd('/');
        if (string.IsNullOrWhiteSpace(baseUrl))
            baseUrl = $"{Request.Scheme}://{Request.Host}";

        var url = $"{baseUrl}/uploads/{relative}/{name}";
        await _log.InfoAsync("SettingsController.UploadEmailImage", "Upload", $"Levél-kép feltöltve: {url} ({file.Length} bájt).");

        return Ok(new { url });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetEmail(EmailTemplateType type)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var template = await _db.EmailTemplates
            .FirstOrDefaultAsync(t => t.WorkspaceId == workspaceId && t.Type == type);
        if (template is not null)
        {
            _db.EmailTemplates.Remove(template);
            await _db.SaveChangesAsync();
        }

        TempData["Message"] = $"Sablon visszaállítva az alapértelmezettre: {Labels.Of(type)}.";
        return RedirectToAction(nameof(Emails));
    }

    private static readonly HashSet<string> AllowedImageExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
}

/// <summary>A levél-szerkesztő „saját linkjeim” listájának egy eleme.</summary>
public record EmailLinkVm(string Label, string Url, bool IsPublished);
