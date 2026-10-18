using System.Security.Claims;
using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<Partner> _hasher;
    private readonly IActivityLogger _log;
    private readonly AdminOptions _admin;
    private readonly foglalas.Services.GoogleOptions _google;

    public AccountController(AppDbContext db, IPasswordHasher<Partner> hasher, IActivityLogger log,
        Microsoft.Extensions.Options.IOptions<AdminOptions> admin,
        Microsoft.Extensions.Options.IOptions<foglalas.Services.GoogleOptions> google)
    {
        _db = db;
        _hasher = hasher;
        _log = log;
        _admin = admin.Value;
        _google = google.Value;
    }

    // ---------- Regisztráció ----------

    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Dashboard");
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim().ToLowerInvariant();

        if (await _db.Partners.AnyAsync(p => p.Email == email))
        {
            ModelState.AddModelError(nameof(model.Email), "Ezzel az email címmel már regisztráltak.");
            return View(model);
        }

        var partner = new Partner
        {
            Email = email,
            DisplayName = string.IsNullOrWhiteSpace(model.DisplayName) ? null : model.DisplayName.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };
        partner.PasswordHash = _hasher.HashPassword(partner, model.Password);

        _db.Partners.Add(partner);
        await _db.SaveChangesAsync();

        await _log.InfoAsync("AccountController.Register", "Register", $"Új partner regisztrált: {partner.Email} (#{partner.Id}).");

        await SignInAsync(partner, isPersistent: true);
        TempData["StartOnboarding"] = true; // az első oldalon induljon a menü-bemutató
        return RedirectToAction("Index", "Dashboard");
    }

    // ---------- Belépés ----------

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Dashboard");
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim().ToLowerInvariant();
        var partner = await _db.Partners.FirstOrDefaultAsync(p => p.Email == email);

        // Egységes hibaüzenet, hogy ne lehessen kideríteni, létezik-e az email.
        const string genericError = "Hibás email vagy jelszó.";

        if (partner is null || !partner.IsActive)
        {
            await _log.InfoAsync("AccountController.Login", "LoginFailed", $"Sikertelen belépés (ismeretlen/inaktív): {email}.");
            ModelState.AddModelError(string.Empty, genericError);
            return View(model);
        }

        // Google-fiókkal létrehozott, jelszó nélküli fiók: nincs mit ellenőrizni. Ugyanazt az
        // általános üzenetet adjuk, mint minden más hibánál — a belépés oldalon külön ki van
        // írva, hogy Google-fiókkal a gombbal kell belépni.
        if (string.IsNullOrEmpty(partner.PasswordHash))
        {
            await _log.InfoAsync("AccountController.Login", "LoginFailed", $"Sikertelen belépés (jelszó nélküli, Google-fiók): {email}.");
            ModelState.AddModelError(string.Empty, genericError);
            return View(model);
        }

        var result = _hasher.VerifyHashedPassword(partner, partner.PasswordHash, model.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            await _log.InfoAsync("AccountController.Login", "LoginFailed", $"Sikertelen belépés (rossz jelszó): {email}.");
            ModelState.AddModelError(string.Empty, genericError);
            return View(model);
        }

        // Ha a hasher újrahashelést javasol (paraméterek frissültek), frissítjük.
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            partner.PasswordHash = _hasher.HashPassword(partner, model.Password);
        }

        partner.LastLoginAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _log.InfoAsync("AccountController.Login", "Login", $"Belépés: {partner.Email} (#{partner.Id}).");

        await SignInAsync(partner, model.RememberMe);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction("Index", "Dashboard");
    }

    // ---------- Belépés Google-fiókkal ----------

    /// <summary>Átirányít a Google beleegyező képernyőjére. POST + antiforgery, hogy egy
    /// idegen oldal ne tudja kéretlenül elindítani a folyamatot.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ExternalLogin(string? returnUrl = null)
    {
        if (!_google.GoogleLoginEnabled)
            return RedirectToAction(nameof(Login));

        var redirect = Url.Action(nameof(ExternalCallback), "Account", new { returnUrl });
        return Challenge(new AuthenticationProperties { RedirectUri = redirect },
            Microsoft.AspNetCore.Authentication.Google.GoogleDefaults.AuthenticationScheme);
    }

    /// <summary>A Google ide tér vissza. Megkeressük vagy létrehozzuk a partner-fiókot,
    /// majd a SAJÁT cookie-nkkal léptetjük be — a nyers Google-identitás nem marad meg.</summary>
    [HttpGet]
    public async Task<IActionResult> ExternalCallback(string? returnUrl = null, string? remoteError = null)
    {
        if (!_google.GoogleLoginEnabled)
            return RedirectToAction(nameof(Login));

        if (!string.IsNullOrEmpty(remoteError))
            return await ExternalFailAsync($"A Google hibát jelzett: {remoteError}", returnUrl);

        var external = await HttpContext.AuthenticateAsync(AuthSchemes.External);
        if (!external.Succeeded || external.Principal is null)
            return await ExternalFailAsync("A Google-belépés nem fejeződött be. Próbáld meg újra.", returnUrl);

        var subject = external.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = external.Principal.FindFirstValue(ClaimTypes.Email)?.Trim().ToLowerInvariant();
        var displayName = external.Principal.FindFirstValue(ClaimTypes.Name);

        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(email))
            return await ExternalFailAsync("A Google nem adta vissza az email címedet, így nem tudunk fiókot azonosítani.", returnUrl);

        // Csak akkor kötünk Google-fiókot egy meglévő, email szerint talált partnerhez, ha a
        // Google megerősítettnek jelöli a címet — különben egy megerősítetlen címmel bárki
        // átvehetne egy létező fiókot. Ha a mező hiányzik, nem blokkolunk (a Google nem
        // minden esetben küldi), csak a kifejezett "false" számít elutasításnak.
        var emailVerified = external.Principal.FindFirstValue(AuthSchemes.EmailVerifiedClaim);
        if (string.Equals(emailVerified, "false", StringComparison.OrdinalIgnoreCase))
            return await ExternalFailAsync("A Google-fiókodban nincs megerősítve az email cím.", returnUrl);

        var partner = await _db.Partners.FirstOrDefaultAsync(p => p.GoogleSubject == subject)
                      ?? await _db.Partners.FirstOrDefaultAsync(p => p.Email == email);

        if (partner is null)
        {
            // Első Google-belépés: jelszó nélküli fiók jön létre. Jelszót később a
            // Beállításokban lehet hozzáadni, ha valaki jelszóval is be akar lépni.
            partner = new Partner
            {
                Email = email,
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim(),
                GoogleSubject = subject,
                PasswordHash = string.Empty,
                CreatedAtUtc = DateTime.UtcNow
            };
            _db.Partners.Add(partner);
            await _db.SaveChangesAsync();
            await _log.InfoAsync("AccountController.ExternalCallback", "Register",
                $"Új partner regisztrált Google-fiókkal: {partner.Email} (#{partner.Id}).");
            TempData["StartOnboarding"] = true;
        }
        else if (partner.GoogleSubject is null)
        {
            // Meglévő, jelszavas fiók összekötése a Google-fiókkal — ugyanaz a megerősített
            // email cím. Innentől mindkét módon be tud lépni.
            partner.GoogleSubject = subject;
            await _db.SaveChangesAsync();
            await _log.InfoAsync("AccountController.ExternalCallback", "LinkGoogle",
                $"Meglévő fiók Google-fiókhoz kötve: {partner.Email} (#{partner.Id}).");
        }

        if (!partner.IsActive)
            return await ExternalFailAsync("Ez a fiók inaktív. Írj nekünk, ha újra szeretnéd használni.", returnUrl);

        partner.LastLoginAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await HttpContext.SignOutAsync(AuthSchemes.External);
        await _log.InfoAsync("AccountController.ExternalCallback", "Login", $"Belépés Google-fiókkal: {partner.Email} (#{partner.Id}).");
        await SignInAsync(partner, isPersistent: true);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction("Index", "Dashboard");
    }

    /// <summary>Eldobja a köztes külső cookie-t, és üzenettel visszaküld a belépésre.</summary>
    private async Task<IActionResult> ExternalFailAsync(string message, string? returnUrl)
    {
        await HttpContext.SignOutAsync(AuthSchemes.External);
        await _log.InfoAsync("AccountController.ExternalCallback", "LoginFailed", $"Google-belépés sikertelen: {message}");
        TempData["ExternalLoginError"] = message;
        return RedirectToAction(nameof(Login), new { returnUrl });
    }

    // ---------- Kilépés ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _log.InfoAsync("AccountController.Logout", "Logout", "Kilépés.");
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    // ---------- Admin: visszalépés a partner felületéről ----------

    /// <summary>A partner nevében belépett admin visszatér a saját fiókjába. Csak akkor, ha a
    /// cookie-ban rögzített eredeti fiók ma is admin (az Admin:Emails lista szerint).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> StopImpersonation()
    {
        var adminId = User.ImpersonatorId();
        if (adminId is null) return RedirectToAction("Index", "Dashboard");

        var impersonatedName = User.Identity?.Name;
        var admin = await _db.Partners.FirstOrDefaultAsync(p => p.Id == adminId);
        if (admin is null || !_admin.IsAdmin(admin.Email))
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        await _log.InfoAsync("AccountController.StopImpersonation", "Impersonate",
            $"Admin ({admin.Email}) kilépett a partner felületéről: {impersonatedName}.");
        await Impersonation.SignInPartnerAsync(HttpContext, admin, _admin, isPersistent: true);
        return RedirectToAction("Subscriptions", "Admin");
    }

    // ---------- Segéd ----------

    private Task SignInAsync(Partner partner, bool isPersistent) =>
        Impersonation.SignInPartnerAsync(HttpContext, partner, _admin, isPersistent);
}
