using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>
/// Vendéglátó egységek (hivatalos / NTAK adatok) önálló kezelése. A partner itt
/// előre felveheti az egységeit, a szálláshely-varázslóban pedig már csak
/// kiválasztja (és szükség esetén felülírja) őket — mivel ezek az adatok
/// jellemzően minden szálláshelynél ugyanazok.
/// </summary>
[Authorize]
public class HostUnitsController : Controller
{
    private readonly AppDbContext _db;
    private readonly IActivityLogger _log;
    private readonly CurrentWorkspaceService _workspace;

    public HostUnitsController(AppDbContext db, IActivityLogger log, CurrentWorkspaceService workspace)
    {
        _db = db;
        _log = log;
        _workspace = workspace;
    }

    public async Task<IActionResult> Index()
    {
        var workspaceId = await _workspace.GetIdAsync();
        var hosts = await _db.HostUnits.AsNoTracking()
            .Where(h => h.WorkspaceId == workspaceId)
            .OrderBy(h => h.OfficialName)
            .ToListAsync();

        var usage = await _db.Properties
            .Where(p => p.WorkspaceId == workspaceId && p.HostUnitId != null)
            .GroupBy(p => p.HostUnitId!.Value)
            .Select(g => new { HostUnitId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.HostUnitId, x => x.Count);
        ViewBag.Usage = usage;

        return View(hosts);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var host = id is int hid
            ? await _db.HostUnits.FirstOrDefaultAsync(h => h.Id == hid && h.WorkspaceId == workspaceId)
            : new HostUnit { WorkspaceId = workspaceId };
        if (host is null) return NotFound();
        return View(host);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, HostUnit input)
    {
        var workspaceId = await _workspace.GetIdAsync();

        HostUnit host;
        if (id is int hid && hid > 0)
        {
            var found = await _db.HostUnits.FirstOrDefaultAsync(h => h.Id == hid && h.WorkspaceId == workspaceId);
            if (found is null) return NotFound();
            host = found;
        }
        else
        {
            host = new HostUnit { WorkspaceId = workspaceId };
            _db.HostUnits.Add(host);
        }

        if (string.IsNullOrWhiteSpace(input.OfficialName))
        {
            ModelState.AddModelError(nameof(HostUnit.OfficialName), "A hivatalos név kötelező.");
            input.Id = host.Id;
            return View(input);
        }

        host.OfficialName = input.OfficialName.Trim();
        host.TaxNumber = input.TaxNumber?.Trim();
        host.NtakRegNumber = input.NtakRegNumber?.Trim();
        host.NtakAccommodationType = input.NtakAccommodationType?.Trim();
        host.NtakCategory = input.NtakCategory?.Trim();
        host.OperatorName = input.OperatorName?.Trim();
        host.ContactName = input.ContactName?.Trim();
        host.Email = input.Email?.Trim();
        host.Phone = input.Phone?.Trim();
        host.BankAccount = input.BankAccount?.Trim();

        await _db.SaveChangesAsync();
        await _log.InfoAsync("HostUnitsController.Edit", id is null ? "Create" : "Update",
            $"Vendéglátó egység mentve: '{host.OfficialName}' (#{host.Id}).");

        TempData["Message"] = $"Vendéglátó egység mentve: {host.OfficialName}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var host = await _db.HostUnits.FirstOrDefaultAsync(h => h.Id == id && h.WorkspaceId == workspaceId);
        if (host is null) return NotFound();

        var inUse = await _db.Properties.CountAsync(p => p.HostUnitId == id);
        if (inUse > 0)
        {
            TempData["Message"] = $"A(z) {host.OfficialName} egységet {inUse} szálláshely használja, ezért nem törölhető.";
            return RedirectToAction(nameof(Index));
        }

        _db.HostUnits.Remove(host);
        await _db.SaveChangesAsync();
        await _log.InfoAsync("HostUnitsController.Delete", "Delete", $"Vendéglátó egység törölve: '{host.OfficialName}' (#{host.Id}).");

        TempData["Message"] = $"Vendéglátó egység törölve: {host.OfficialName}.";
        return RedirectToAction(nameof(Index));
    }
}
