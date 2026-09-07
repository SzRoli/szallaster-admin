using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>
/// Elnevezett ár- és naptárszabályok kezelése. A partner szabályokat hoz létre,
/// majd az apartman-törzsben rendeli őket az egyes apartmanokhoz.
/// </summary>
[Authorize]
public class RulesController : Controller
{
    private readonly AppDbContext _db;
    private readonly IActivityLogger _log;
    private readonly CurrentWorkspaceService _workspace;

    public RulesController(AppDbContext db, IActivityLogger log, CurrentWorkspaceService workspace)
    {
        _db = db;
        _log = log;
        _workspace = workspace;
    }

    // ==================== Árszabályok ====================

    public IActionResult Prices()
    {
        return RedirectToAction("Index", "Apartments");
    }

    public async Task<IActionResult> PriceEdit(int? id)
    {
        var workspaceId = await _workspace.GetIdAsync();

        PriceRule rule;
        if (id is null or 0)
        {
            rule = new PriceRule
            {
                Name = "",
                Items = { new PriceRuleItem { MonthFrom = 1, MonthTo = 12 } }
            };
        }
        else
        {
            var found = await _db.PriceRules
                .Where(r => r.Id == id && r.WorkspaceId == workspaceId)
                .Include(r => r.Items)
                .FirstOrDefaultAsync();
            if (found is null) return NotFound();
            rule = found;
        }

        return View(rule);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePrice(int id, string name, List<PriceRuleItem> items)
    {
        var workspaceId = await _workspace.GetIdAsync();

        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Adj nevet az árszabálynak.";
            return RedirectToAction(nameof(PriceEdit), new { id });
        }

        PriceRule rule;
        if (id == 0)
        {
            rule = new PriceRule { WorkspaceId = workspaceId };
            _db.PriceRules.Add(rule);
        }
        else
        {
            var found = await _db.PriceRules
                .Where(r => r.Id == id && r.WorkspaceId == workspaceId)
                .Include(r => r.Items)
                .FirstOrDefaultAsync();
            if (found is null) return NotFound();
            rule = found;
        }

        rule.Name = name.Trim();
        rule.Items.Clear();
        foreach (var it in items.Where(i =>
                     i.MonthFrom is >= 1 and <= 12 && i.MonthTo is >= 1 and <= 12
                     && (i.FixedPrice.HasValue || i.WeekdayPrice.HasValue || i.WeekendPrice.HasValue || i.HolidayPrice.HasValue)))
        {
            rule.Items.Add(new PriceRuleItem
            {
                MonthFrom = it.MonthFrom,
                MonthTo = it.MonthTo,
                FixedPrice = it.FixedPrice,
                WeekdayPrice = it.WeekdayPrice,
                WeekendPrice = it.WeekendPrice,
                HolidayPrice = it.HolidayPrice,
                HolidayExtendDays = Math.Clamp(it.HolidayExtendDays, 0, 14)
            });
        }

        await _db.SaveChangesAsync();
        await _log.InfoAsync("RulesController.SavePrice", id == 0 ? "Create" : "Update",
            $"Árszabály mentve: '{rule.Name}' (#{rule.Id}, {rule.Items.Count} tétel).");

        TempData["Message"] = $"Árszabály elmentve: {rule.Name}.";
        return RedirectToAction(nameof(Prices));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePrice(int id)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var rule = await _db.PriceRules.FirstOrDefaultAsync(r => r.Id == id && r.WorkspaceId == workspaceId);
        if (rule is null) return NotFound();

        // Előbb a hozzárendelések ürítése (az FK a DB-ben NO ACTION).
        await _db.Apartments
            .Where(a => a.PriceRuleId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.PriceRuleId, (int?)null));

        _db.PriceRules.Remove(rule);
        await _db.SaveChangesAsync();
        await _log.InfoAsync("RulesController.DeletePrice", "Delete", $"Árszabály törölve: '{rule.Name}' (#{rule.Id}).");
        TempData["Message"] = $"Árszabály törölve: {rule.Name}.";
        return RedirectToAction(nameof(Prices));
    }

    // ==================== Naptár-szabályok ====================

    public async Task<IActionResult> Availability()
    {
        var workspaceId = await _workspace.GetIdAsync();
        var rules = await _db.AvailabilityRules
            .Where(r => r.WorkspaceId == workspaceId)
            .OrderBy(r => r.Name)
            .ToListAsync();

        ViewBag.UsageByRule = await _db.Apartments
            .Where(a => a.WorkspaceId == workspaceId && a.AvailabilityRuleId != null)
            .GroupBy(a => a.AvailabilityRuleId!.Value)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

        return View(rules);
    }

    public async Task<IActionResult> AvailabilityEdit(int? id)
    {
        var workspaceId = await _workspace.GetIdAsync();

        if (id is null or 0) return View(new AvailabilityRule());

        var rule = await _db.AvailabilityRules.FirstOrDefaultAsync(r => r.Id == id && r.WorkspaceId == workspaceId);
        if (rule is null) return NotFound();
        return View(rule);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAvailability(AvailabilityRule input)
    {
        var workspaceId = await _workspace.GetIdAsync();

        if (string.IsNullOrWhiteSpace(input.Name))
        {
            TempData["Error"] = "Adj nevet a naptár-szabálynak.";
            return RedirectToAction(nameof(AvailabilityEdit), new { id = input.Id });
        }

        AvailabilityRule rule;
        if (input.Id == 0)
        {
            rule = new AvailabilityRule { WorkspaceId = workspaceId };
            _db.AvailabilityRules.Add(rule);
        }
        else
        {
            var found = await _db.AvailabilityRules.FirstOrDefaultAsync(r => r.Id == input.Id && r.WorkspaceId == workspaceId);
            if (found is null) return NotFound();
            rule = found;
        }

        rule.Name = input.Name.Trim();
        rule.OpenAllYear = input.OpenAllYear;
        rule.MonthFrom = Math.Clamp(input.MonthFrom, 1, 12);
        rule.MonthTo = Math.Clamp(input.MonthTo, 1, 12);
        rule.WeekendsOnly = input.WeekendsOnly;
        rule.MinNights = Math.Clamp(input.MinNights, 1, 365);
        rule.MaxNights = Math.Clamp(Math.Max(input.MaxNights, rule.MinNights), 1, 365);
        rule.CheckInTime = input.CheckInTime;
        rule.CheckOutTime = input.CheckOutTime;

        await _db.SaveChangesAsync();
        await _log.InfoAsync("RulesController.SaveAvailability", input.Id == 0 ? "Create" : "Update",
            $"Naptár-szabály mentve: '{rule.Name}' (#{rule.Id}).");

        TempData["Message"] = $"Naptár-szabály elmentve: {rule.Name}.";
        return RedirectToAction(nameof(Availability));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int id)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var rule = await _db.AvailabilityRules.FirstOrDefaultAsync(r => r.Id == id && r.WorkspaceId == workspaceId);
        if (rule is null) return NotFound();

        // Előbb a hozzárendelések ürítése (az FK a DB-ben NO ACTION).
        await _db.Apartments
            .Where(a => a.AvailabilityRuleId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.AvailabilityRuleId, (int?)null));

        _db.AvailabilityRules.Remove(rule);
        await _db.SaveChangesAsync();
        await _log.InfoAsync("RulesController.DeleteAvailability", "Delete", $"Naptár-szabály törölve: '{rule.Name}' (#{rule.Id}).");
        TempData["Message"] = $"Naptár-szabály törölve: {rule.Name}.";
        return RedirectToAction(nameof(Availability));
    }
}
