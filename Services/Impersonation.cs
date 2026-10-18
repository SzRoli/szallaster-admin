using System.Security.Claims;
using foglalas.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace foglalas.Services;

/// <summary>
/// Partner-bejelentkezés és az admin „belépés partnerként” (impersonation) funkció.
///
/// Partnerként belépve az admin a partner SAJÁT azonosítójával (NameIdentifier) kap cookie-t —
/// így minden meglévő jogosultság-ellenőrzés (munkaterület, oldalak, szállások...) pontosan
/// azt engedi, amit a partner is lát/szerkeszthet. Az admin Admin szerepet ilyenkor NEM kap
/// (a partner felülete jelenik meg), a visszalépéshez és az admin-módhoz szükséges adat a
/// <see cref="ImpersonatorIdClaim"/> igényekben él. A cookie titkosított és aláírt, ezért
/// ezek az igények kliens-oldalon nem hamisíthatók.
/// </summary>
public static class Impersonation
{
    public const string ImpersonatorIdClaim = "urn:szallaster:impersonator_id";
    public const string ImpersonatorEmailClaim = "urn:szallaster:impersonator_email";

    /// <summary>A partner-felület munkaterület-választó cookie-ja (CurrentWorkspaceService).</summary>
    private const string WorkspaceCookie = "wsid";

    /// <summary>Partner bejelentkeztetése. <paramref name="impersonator"/> megadásakor az admin
    /// lép be a partner nevében (Admin szerep nélkül, visszalépési adattal).</summary>
    public static async Task SignInPartnerAsync(HttpContext ctx, Partner partner, AdminOptions admin,
        bool isPersistent, Partner? impersonator = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, partner.Id.ToString()),
            new(ClaimTypes.Email, partner.Email),
            new(ClaimTypes.Name, partner.DisplayName ?? partner.Email)
        };

        if (impersonator is not null)
        {
            claims.Add(new Claim(ImpersonatorIdClaim, impersonator.Id.ToString()));
            claims.Add(new Claim(ImpersonatorEmailClaim, impersonator.Email));
        }
        // Admin szerep, ha az email szerepel az appsettings Admin:Emails listájában.
        else if (admin.IsAdmin(partner.Email))
        {
            claims.Add(new Claim(ClaimTypes.Role, "Admin"));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        // Partner-váltáskor a korábbi munkaterület-választás nem érvényes (a szolgáltatás úgyis
        // validálná, de így biztosan a partner első munkaterülete nyílik meg).
        if (impersonator is not null || ctx.User.IsImpersonating())
            ctx.Response.Cookies.Delete(WorkspaceCookie);

        await ctx.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = isPersistent,
                // A partnerként belépés rövidebb életű, mint a normál munkamenet.
                ExpiresUtc = DateTimeOffset.UtcNow.Add(impersonator is null ? TimeSpan.FromDays(14) : TimeSpan.FromHours(8))
            });
    }

    /// <summary>Admin lépett-e be egy partner nevében.</summary>
    public static bool IsImpersonating(this ClaimsPrincipal user) =>
        user.HasClaim(c => c.Type == ImpersonatorIdClaim);

    public static int? ImpersonatorId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ImpersonatorIdClaim), out var id) ? id : null;

    public static string? ImpersonatorEmail(this ClaimsPrincipal user) => user.FindFirstValue(ImpersonatorEmailClaim);

    /// <summary>Admin-mód: a saját fiókjában dolgozó admin, vagy a partner nevében belépett admin.
    /// Csak admin-módban érhetők el az admin-eszközök (pl. AI-os oldalszerkesztés).</summary>
    public static bool IsAdminMode(this ClaimsPrincipal user) => user.IsInRole("Admin") || user.IsImpersonating();
}
