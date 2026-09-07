using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>Kimutatások — először az idegenforgalmi adó (IFA) havi/éves összesítése.</summary>
[Authorize]
public class ReportsController : Controller
{
    private readonly AppDbContext _db;
    private readonly CurrentWorkspaceService _workspace;

    public ReportsController(AppDbContext db, CurrentWorkspaceService workspace)
    {
        _db = db;
        _workspace = workspace;
    }

    public async Task<IActionResult> Ifa(int? year)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var y = year ?? DateTime.Today.Year;
        var from = new DateOnly(y, 1, 1);
        var to = new DateOnly(y + 1, 1, 1);

        // A jóváhagyott foglalások IFA-ja a tárgyévben (érkezés napja szerint).
        var rows = (await _db.Bookings.AsNoTracking()
                .Where(b => b.WorkspaceId == workspaceId
                            && b.Status == BookingStatus.Confirmed
                            && b.StartDate >= from && b.StartDate < to)
                .Select(b => new { b.StartDate, b.EndDate, b.TouristTaxAmount, b.Adults })
                .ToListAsync())
            .Select(b => new { b.StartDate, b.TouristTaxAmount, b.Adults, Nights = b.EndDate.DayNumber - b.StartDate.DayNumber })
            .ToList();

        var vm = new IfaReportVm { Year = y };
        foreach (var g in rows.GroupBy(r => r.StartDate.Month))
        {
            vm.Months[g.Key - 1] = new IfaReportVm.MonthRow
            {
                Month = g.Key,
                Amount = g.Sum(x => x.TouristTaxAmount),
                Bookings = g.Count(),
                GuestNights = g.Sum(x => x.Adults * x.Nights)
            };
        }

        vm.PendingAmount = await _db.Bookings.AsNoTracking()
            .Where(b => b.WorkspaceId == workspaceId
                        && b.Status == BookingStatus.Pending
                        && b.StartDate >= from && b.StartDate < to)
            .SumAsync(b => b.TouristTaxAmount);

        vm.AvailableYears = await _db.Bookings.AsNoTracking()
            .Where(b => b.WorkspaceId == workspaceId)
            .Select(b => b.StartDate.Year)
            .Distinct()
            .OrderByDescending(x => x)
            .ToListAsync();
        if (!vm.AvailableYears.Contains(y)) vm.AvailableYears.Insert(0, y);

        return View(vm);
    }
}

public class IfaReportVm
{
    public int Year { get; set; }
    public MonthRow?[] Months { get; } = new MonthRow?[12];
    public decimal PendingAmount { get; set; }
    public List<int> AvailableYears { get; set; } = new();

    public decimal YearTotal => Months.Sum(m => m?.Amount ?? 0);
    public int YearGuestNights => Months.Sum(m => m?.GuestNights ?? 0);

    public class MonthRow
    {
        public int Month { get; set; }
        public decimal Amount { get; set; }
        public int Bookings { get; set; }
        public int GuestNights { get; set; }
    }
}
