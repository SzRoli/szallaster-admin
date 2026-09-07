using foglalas.Data;
using foglalas.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Services;

/// <summary>
/// Melyik munkaterületet nézi épp a bejelentkezett partner. Nem az auth-cookie-ban él
/// (azt nem akarjuk minden váltásnál újragenerálni) — egy sima, kis élettartamú cookie
/// ("wsid") tárolja a kiválasztott Workspace Id-ját, ezt ez a szolgáltatás validálja a
/// bejelentkezett partner ellen (hogy más partner munkaterületét ne lehessen csak a
/// cookie átírásával "belőni").
/// </summary>
public class CurrentWorkspaceService
{
    private const string CookieName = "wsid";

    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _http;

    public CurrentWorkspaceService(AppDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    /// <summary>
    /// A jelenleg kiválasztott munkaterület Id-ja. Ha a cookie hiányzik vagy érvénytelen
    /// (nem a bejelentkezett partneré, vagy inaktív), a partner legrégebbi munkaterületét
    /// választja és beállítja a cookie-t — ha a partnernek még egyáltalán nincs
    /// munkaterülete (nem fordulhat elő a lazy-create miatt, de defenzívan), létrehoz egyet.
    /// </summary>
    public async Task<int> GetIdAsync()
    {
        var partnerId = _http.HttpContext!.User.GetPartnerId()!.Value;
        var ctx = _http.HttpContext;

        if (int.TryParse(ctx.Request.Cookies[CookieName], out var cookieId))
        {
            var owned = await _db.Workspaces.AsNoTracking()
                .AnyAsync(w => w.Id == cookieId && w.PartnerId == partnerId && w.IsActive);
            if (owned) return cookieId;
        }

        var workspace = await _db.Workspaces.AsNoTracking()
            .Where(w => w.PartnerId == partnerId && w.IsActive)
            .OrderBy(w => w.CreatedAtUtc)
            .FirstOrDefaultAsync();

        if (workspace is null)
        {
            var created = await GetOrCreateFirstAsync(partnerId);
            SetCookie(ctx, created.Id);
            return created.Id;
        }

        SetCookie(ctx, workspace.Id);
        return workspace.Id;
    }

    /// <summary>Váltás: ownership-ellenőrzés után beállítja a cookie-t az új munkaterületre.</summary>
    public async Task<bool> SwitchAsync(int workspaceId)
    {
        var partnerId = _http.HttpContext!.User.GetPartnerId()!.Value;
        var owned = await _db.Workspaces.AsNoTracking()
            .AnyAsync(w => w.Id == workspaceId && w.PartnerId == partnerId && w.IsActive);
        if (!owned) return false;

        SetCookie(_http.HttpContext, workspaceId);
        return true;
    }

    /// <summary>A váltó dropdown-hoz: a bejelentkezett partner összes aktív munkaterülete.</summary>
    public async Task<List<Workspace>> ListForCurrentPartnerAsync()
    {
        var partnerId = _http.HttpContext!.User.GetPartnerId()!.Value;
        return await _db.Workspaces.AsNoTracking()
            .Where(w => w.PartnerId == partnerId && w.IsActive)
            .OrderBy(w => w.CreatedAtUtc)
            .ToListAsync();
    }

    /// <summary>Új munkaterület létrehozása (regisztrációkor, vagy a "+ Új munkaterület" gombra).</summary>
    public async Task<Workspace> CreateAsync(int partnerId, string name)
    {
        var workspace = new Workspace
        {
            PartnerId = partnerId,
            Name = string.IsNullOrWhiteSpace(name) ? "Saját munkaterület" : name.Trim()
        };
        _db.Workspaces.Add(workspace);
        await _db.SaveChangesAsync();
        return workspace;
    }

    /// <summary>Regisztrációkor / defenzív fallback: az adott partner első munkaterülete, ha még nincs.</summary>
    public async Task<Workspace> GetOrCreateFirstAsync(int partnerId)
    {
        var existing = await _db.Workspaces.FirstOrDefaultAsync(w => w.PartnerId == partnerId);
        if (existing is not null) return existing;

        var partner = await _db.Partners.FirstAsync(p => p.Id == partnerId);
        return await CreateAsync(partnerId, partner.DisplayName ?? "Saját munkaterület");
    }

    private static void SetCookie(HttpContext ctx, int workspaceId)
    {
        ctx.Response.Cookies.Append(CookieName, workspaceId.ToString(), new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddYears(1)
        });
    }
}
