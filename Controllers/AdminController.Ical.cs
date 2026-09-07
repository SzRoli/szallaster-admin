using foglalas.Models;
using foglalas.Services.Ical;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>
/// Üzemeltetői áttekintő a naptár-szinkronról: MINDEN partner MINDEN foglalható
/// egysége egy listában — a mi általunk generált iCal cím és a partner által
/// beillesztett külső címek, a legutóbbi szinkron eredményével együtt.
/// </summary>
public partial class AdminController
{
    public async Task<IActionResult> Ical(int? partnerId, bool onlyLinked, [FromServices] IcalService ical)
    {
        var apartments = await _db.Apartments
            .Include(a => a.Property)
            .Include(a => a.IcalFeeds)
            .Include(a => a.Workspace).ThenInclude(w => w!.Partner)
            .Where(a => partnerId == null || a.Workspace!.PartnerId == partnerId)
            .OrderBy(a => a.Workspace!.PartnerId).ThenBy(a => a.Property!.Name).ThenBy(a => a.Name)
            .ToListAsync();

        // Az admin oldalon is generálódik a hiányzó token: így a lista bármikor megnyitva
        // MINDEN egységnél kész linket mutat, akkor is, ha a partner még sosem járt ott.
        await ical.EnsureTokensAsync(apartments);

        var vm = new AdminIcalVm
        {
            PartnerId = partnerId,
            OnlyLinked = onlyLinked,
            Rows = apartments
                .Where(a => !onlyLinked || a.IcalFeeds.Count > 0)
                .Select(a => new AdminIcalRow
                {
                    PartnerId = a.Workspace?.PartnerId ?? 0,
                    PartnerName = a.Workspace?.Partner?.DisplayName
                                  ?? a.Workspace?.Partner?.Email
                                  ?? $"#{a.Workspace?.PartnerId}",
                    WorkspaceName = a.Workspace?.Name ?? "—",
                    PropertyName = a.Property?.Name ?? "Önálló egység",
                    UnitName = a.Name,
                    ApartmentId = a.Id,
                    UnitActive = a.IsActive,
                    ExportUrl = ical.ExportUrl(a.IcalToken, Request),
                    Feeds = a.IcalFeeds.OrderBy(f => f.Channel).ThenBy(f => f.Id).ToList()
                })
                .ToList(),
            Partners = (await _db.Partners.AsNoTracking()
                    .OrderBy(p => p.DisplayName ?? p.Email)
                    .Select(p => new { p.Id, Name = p.DisplayName ?? p.Email })
                    .ToListAsync())
                .Select(p => (p.Id, p.Name))
                .ToList()
        };

        return View(vm);
    }

    /// <summary>Azonnali szinkron az összes (vagy a szűrt partner) aktív címére.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IcalSyncNow(int? partnerId, [FromServices] IcalService ical)
    {
        var feeds = await _db.IcalFeeds
            .Where(f => f.IsActive && (partnerId == null || f.Workspace!.PartnerId == partnerId))
            .ToListAsync();

        var ok = 0;
        var failed = 0;
        foreach (var feed in feeds)
        {
            var result = await ical.SyncFeedAsync(feed);
            if (result.Ok) ok++; else failed++;
            await _db.SaveChangesAsync();
        }

        TempData["Message"] = $"Szinkron lefutott: {ok} sikeres, {failed} sikertelen naptár.";
        return RedirectToAction(nameof(Ical), new { partnerId });
    }
}
