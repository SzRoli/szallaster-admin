using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>
/// Munkaterületek kezelése: lista, létrehozás, átnevezés, törlés, váltás. Egy Partner
/// (login) tetszőleges számú munkaterületet birtokolhat — mindegyik teljesen önálló
/// "üzlet" (szállások, foglalások, oldalak/design), ugyanazzal a bejelentkezéssel.
/// </summary>
[Authorize]
public class WorkspacesController : Controller
{
    private readonly AppDbContext _db;
    private readonly IActivityLogger _log;
    private readonly CurrentWorkspaceService _workspace;

    public WorkspacesController(AppDbContext db, IActivityLogger log, CurrentWorkspaceService workspace)
    {
        _db = db;
        _log = log;
        _workspace = workspace;
    }

    public async Task<IActionResult> Index()
    {
        var partnerId = User.GetPartnerId()!.Value;
        var workspaces = await _db.Workspaces.AsNoTracking()
            .Where(w => w.PartnerId == partnerId && w.IsActive)
            .OrderBy(w => w.CreatedAtUtc)
            .ToListAsync();

        ViewBag.CurrentWorkspaceId = await _workspace.GetIdAsync();
        return View(workspaces);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name)
    {
        var partnerId = User.GetPartnerId()!.Value;
        var workspace = await _workspace.CreateAsync(partnerId, name);
        await _workspace.SwitchAsync(workspace.Id);

        await _log.InfoAsync("WorkspacesController.Create", "Create", $"Új munkaterület: '{workspace.Name}' (#{workspace.Id}).");
        TempData["Message"] = $"Munkaterület létrehozva: {workspace.Name}. Most ezt szerkeszted.";
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rename(int id, string name)
    {
        var partnerId = User.GetPartnerId()!.Value;
        var workspace = await _db.Workspaces.FirstOrDefaultAsync(w => w.Id == id && w.PartnerId == partnerId);
        if (workspace is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(name))
        {
            workspace.Name = name.Trim();
            await _db.SaveChangesAsync();
            await _log.InfoAsync("WorkspacesController.Rename", "Update", $"Munkaterület átnevezve: '{workspace.Name}' (#{workspace.Id}).");
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Switch(int id, string? returnUrl)
    {
        if (!await _workspace.SwitchAsync(id)) return NotFound();

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var partnerId = User.GetPartnerId()!.Value;
        var workspaces = await _db.Workspaces
            .Where(w => w.PartnerId == partnerId && w.IsActive)
            .OrderBy(w => w.CreatedAtUtc)
            .ToListAsync();
        var workspace = workspaces.FirstOrDefault(w => w.Id == id);
        if (workspace is null) return NotFound();

        if (workspaces.Count <= 1)
        {
            TempData["Error"] = "Az utolsó munkaterületed nem törölhető.";
            return RedirectToAction(nameof(Index));
        }

        // A Booking/DayPrice/CalendarBlock védetten (Restrict) kapcsolódik a munkaterülethez —
        // amíg van bennük adat, a törlés a DB-szinten elutasítja, itt csak inaktiváljuk.
        var hasProtectedData = await _db.Bookings.AnyAsync(b => b.WorkspaceId == id)
            || await _db.DayPrices.AnyAsync(d => d.WorkspaceId == id)
            || await _db.CalendarBlocks.AnyAsync(c => c.WorkspaceId == id);
        if (hasProtectedData)
        {
            workspace.IsActive = false;
            await _db.SaveChangesAsync();
            TempData["Message"] = $"'{workspace.Name}' inaktiválva (foglalások/naptár-adatok miatt nem törölhető teljesen).";
        }
        else
        {
            _db.Workspaces.Remove(workspace);
            await _db.SaveChangesAsync();
            TempData["Message"] = $"Munkaterület törölve: {workspace.Name}.";
        }

        await _log.InfoAsync("WorkspacesController.Delete", "Delete", $"Munkaterület törölve/inaktiválva: '{workspace.Name}' (#{workspace.Id}).");

        // Ha az épp aktívat töröltük/inaktiváltuk, a cookie egy másik munkaterületre álljon át.
        await _workspace.GetIdAsync();
        return RedirectToAction("Index", "Dashboard");
    }
}
