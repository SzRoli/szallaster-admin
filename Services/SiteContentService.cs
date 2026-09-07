using foglalas.Data;
using foglalas.Models;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Services;

/// <summary>
/// A munkaterület közös design-beállításának (Site/SiteContent) elérése — ezt örökli
/// minden aloldal (fejléc-menü, téma, lábléc). Egy helyen kezeli a "még nincs elmentve"
/// esetet, hogy a hívóknak ne kelljen null-t kezelniük vagy alapértéket gyártaniuk.
/// </summary>
public class SiteContentService
{
    private readonly AppDbContext _db;

    public SiteContentService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Csak olvasásra: ha a munkaterületnek még nincs elmentett design-ja, alapértelmezettet ad vissza (nem ment).</summary>
    public async Task<SiteContent> GetAsync(int workspaceId)
    {
        var json = await _db.Sites.AsNoTracking()
            .Where(s => s.WorkspaceId == workspaceId)
            .Select(s => s.JsonModel)
            .FirstOrDefaultAsync();
        if (json is not null) return SiteContent.FromJson(json);

        var workspace = await _db.Workspaces.AsNoTracking().Where(w => w.Id == workspaceId)
            .Select(w => new { w.Name, w.Slug }).FirstOrDefaultAsync();
        return SiteContent.CreateDefault(workspace?.Name ?? "Új oldal", workspaceId, workspace?.Slug);
    }

    /// <summary>Létrehozza a munkaterület design-sorát, ha még nincs (pl. az első oldal létrehozásakor).</summary>
    public async Task<Site> GetOrCreateAsync(int workspaceId)
    {
        var site = await _db.Sites.FirstOrDefaultAsync(s => s.WorkspaceId == workspaceId);
        if (site is not null) return site;

        var workspace = await _db.Workspaces.FirstAsync(w => w.Id == workspaceId);
        site = new Site
        {
            WorkspaceId = workspaceId,
            JsonModel = SiteContent.CreateDefault(workspace.Name, workspaceId, workspace.Slug).ToJson()
        };
        _db.Sites.Add(site);
        await _db.SaveChangesAsync();
        return site;
    }
}
