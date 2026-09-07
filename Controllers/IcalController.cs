using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using foglalas.Services.Ical;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>
/// Csatorna-szinkron iCal-lal. Két dolgot csinál:
///
/// 1. KIADJA a saját naptárunkat: a /ical/{token}.ics cím bejelentkezés nélkül elérhető
///    (a Booking.com és a Szállás.hu szervere kéri le), és a token az egyetlen kulcs hozzá.
/// 2. KEZELI a partner által megadott külső naptár-címeket (felvétel, módosítás, törlés,
///    azonnali szinkron).
/// </summary>
[Authorize]
public class IcalController : Controller
{
    private readonly AppDbContext _db;
    private readonly IcalService _ical;
    private readonly CurrentWorkspaceService _workspace;
    private readonly IActivityLogger _log;

    public IcalController(AppDbContext db, IcalService ical, CurrentWorkspaceService workspace, IActivityLogger log)
    {
        _db = db;
        _ical = ical;
        _workspace = workspace;
        _log = log;
    }

    // ---------------- Publikus export ----------------

    /// <summary>
    /// Az egység foglaltsága .ics fájlként. Bejelentkezés nélkül elérhető: a csatornák
    /// szervere hívja, ott nincs semmilyen bejelentkezés. A védelmet a kitalálhatatlan
    /// token adja, és a válasz nem tartalmaz vendégadatot — csak a foglalt időszakokat.
    /// </summary>
    [AllowAnonymous]
    public async Task<IActionResult> Export(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return NotFound();

        var apartment = await _db.Apartments.AsNoTracking()
            .FirstOrDefaultAsync(a => a.IcalToken == token);
        if (apartment is null) return NotFound();

        var ics = await _ical.BuildExportAsync(apartment);

        // A csatornák időnként újrakérik; a válasz mindig frissen készül, ne kerüljön cache-be.
        Response.Headers.CacheControl = "no-store, max-age=0";
        return File(System.Text.Encoding.UTF8.GetBytes(ics), "text/calendar; charset=utf-8");
    }

    // ---------------- Partneri felület ----------------

    /// <summary>Minden foglalható egység: a mi linkünk + a partner külső naptár-címei.</summary>
    public async Task<IActionResult> Index()
    {
        var workspaceId = await _workspace.GetIdAsync();

        var apartments = await _db.Apartments
            .Where(a => a.WorkspaceId == workspaceId)
            .Include(a => a.Property)
            .Include(a => a.IcalFeeds)
            .OrderBy(a => a.Property!.Name).ThenBy(a => a.Name)
            .ToListAsync();

        // A link magától létrejön — a partnernek semmit nem kell "engedélyeznie" hozzá.
        await _ical.EnsureTokensAsync(apartments);

        var vm = new IcalPageVm
        {
            Units = apartments.Select(a => new IcalUnitVm
            {
                ApartmentId = a.Id,
                UnitName = a.Name,
                PropertyName = a.Property?.Name ?? "Önálló egység",
                ExportUrl = _ical.ExportUrl(a.IcalToken, Request),
                UnitCount = Math.Max(1, a.UnitCount),
                IsActive = a.IsActive,
                Feeds = a.IcalFeeds.OrderBy(f => f.Channel).ThenBy(f => f.Id).ToList()
            }).ToList()
        };

        return View(vm);
    }

    /// <summary>Külső naptár-cím felvétele vagy módosítása egy egységhez.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveFeed(int? id, int apartmentId, ChannelType channel, string? label, string url)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var apartment = await _db.Apartments
            .FirstOrDefaultAsync(a => a.Id == apartmentId && a.WorkspaceId == workspaceId);
        if (apartment is null) return NotFound();

        url = (url ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(url))
        {
            TempData["Error"] = "Add meg a csatornától kapott iCal címet.";
            return RedirectToAction(nameof(Index));
        }

        // Már itt jelezzük, ha a cím nyilvánvalóan rossz — ne a háttérfolyamat derítse ki.
        try
        {
            url = IcalService.NormalizeUrl(url).ToString();
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }

        var duplicate = await _db.IcalFeeds.AnyAsync(f =>
            f.ApartmentId == apartmentId && f.Url == url && (id == null || f.Id != id));
        if (duplicate)
        {
            TempData["Error"] = "Ez a cím már szerepel ennél az egységnél.";
            return RedirectToAction(nameof(Index));
        }

        IcalFeed feed;
        if (id is > 0)
        {
            var found = await _db.IcalFeeds
                .FirstOrDefaultAsync(f => f.Id == id && f.WorkspaceId == workspaceId);
            if (found is null) return NotFound();
            feed = found;
        }
        else
        {
            feed = new IcalFeed { WorkspaceId = workspaceId, ApartmentId = apartmentId };
            _db.IcalFeeds.Add(feed);
        }

        var urlChanged = feed.Url != url;
        feed.Channel = channel;
        feed.Label = channel == ChannelType.Other ? label?.Trim() : null;
        feed.Url = url;
        feed.IsActive = true;

        if (urlChanged)
        {
            // Új cím → tiszta lap: a régi cím zárolásai nem érvényesek az újra.
            await RemoveBlocksAsync(feed.Id);
            feed.LastStatus = IcalSyncStatus.Pending;
            feed.LastError = null;
            feed.LastEventCount = 0;
            feed.ConsecutiveFailures = 0;
        }

        await _db.SaveChangesAsync();
        await _log.InfoAsync("IcalController.SaveFeed", id is > 0 ? "Update" : "Create",
            $"iCal cím mentve: egység #{apartmentId}, csatorna {feed.DisplayName}.");

        // Rögtön le is szinkronizáljuk, hogy a partner azonnal lássa, jó-e a cím.
        var result = await _ical.SyncFeedAsync(feed);
        await _db.SaveChangesAsync();

        TempData[result.Ok ? "Message" : "Error"] = result.Ok
            ? $"Cím mentve — {result.Events} foglalt időszak érkezett a(z) {feed.DisplayName} naptárából."
            : $"A cím mentve, de a letöltés nem sikerült: {result.Error}";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Cím szüneteltetése / újraindítása (a cím megmarad).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFeed(int id)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var feed = await _db.IcalFeeds.FirstOrDefaultAsync(f => f.Id == id && f.WorkspaceId == workspaceId);
        if (feed is null) return NotFound();

        feed.IsActive = !feed.IsActive;
        if (!feed.IsActive)
            // Szünetelés = a csatorna zárolásai se éljenek tovább, különben "beragadnának".
            await RemoveBlocksAsync(feed.Id);

        await _db.SaveChangesAsync();
        TempData["Message"] = feed.IsActive ? "Szinkron újraindítva." : "Szinkron szüneteltetve.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Cím törlése — a belőle származó zárolásokkal együtt.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFeed(int id)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var feed = await _db.IcalFeeds.FirstOrDefaultAsync(f => f.Id == id && f.WorkspaceId == workspaceId);
        if (feed is null) return NotFound();

        await RemoveBlocksAsync(feed.Id);
        _db.IcalFeeds.Remove(feed);
        await _db.SaveChangesAsync();

        await _log.InfoAsync("IcalController.DeleteFeed", "Delete", $"iCal cím törölve: #{id}.");
        TempData["Message"] = "Cím törölve — a belőle származó zárolások is megszűntek.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Azonnali szinkron: a munkaterület összes aktív címére (nem várunk 12 percet).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncNow(int? apartmentId)
    {
        var workspaceId = await _workspace.GetIdAsync();

        var feeds = await _db.IcalFeeds
            .Where(f => f.WorkspaceId == workspaceId && f.IsActive
                        && (apartmentId == null || f.ApartmentId == apartmentId))
            .ToListAsync();

        if (feeds.Count == 0)
        {
            TempData["Error"] = "Nincs mit szinkronizálni — még nincs rögzített külső naptár-cím.";
            return RedirectToAction(nameof(Index));
        }

        var ok = 0;
        var failed = 0;
        foreach (var feed in feeds)
        {
            var result = await _ical.SyncFeedAsync(feed);
            if (result.Ok) ok++; else failed++;
            await _db.SaveChangesAsync();
        }

        TempData[failed > 0 ? "Error" : "Message"] = failed > 0
            ? $"Szinkron kész: {ok} sikeres, {failed} sikertelen. A hibás címeknél lent látod az okot."
            : $"Szinkron kész: {ok} naptár frissítve.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Egy címhez tartozó importált zárolások törlése. Azért kézzel (és nem adatbázis-szintű
    /// cascade-del), mert a CalendarBlocks már az Apartments felől cascade-el, két útvonalat
    /// pedig az SQL Server nem enged.
    /// </summary>
    private async Task RemoveBlocksAsync(int feedId)
    {
        if (feedId <= 0) return;
        await _db.CalendarBlocks.Where(b => b.IcalFeedId == feedId).ExecuteDeleteAsync();
    }
}
