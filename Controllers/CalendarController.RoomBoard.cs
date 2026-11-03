using System.Text.RegularExpressions;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>
/// Szobatábla: a szobaszámos szálláshely (jellemzően szálloda) szobái két látványos nézetben —
/// homlokzat (emeletek, ajtók) és folyosós alaprajz. Az emeletet a szobaszám adja (0xx földszint,
/// 1xx 1. emelet…). Az adatokat egy JSON-modell viszi a kliensre; a műveletek (áthelyezés,
/// jóváhagyás, kiosztás) a naptár meglévő végpontjait hívják.
/// </summary>
public partial class CalendarController
{
    private const int BoardDays = 14;

    private static readonly string[] TypePalette =
        { "#5b7fa6", "#7b68a6", "#3e8c7a", "#a35d57", "#b0884a", "#4f8aa0", "#8a5a8f", "#6b8f3e" };

    private static readonly Regex LeadingNumber = new(@"^\d+", RegexOptions.Compiled);

    public async Task<IActionResult> RoomBoard(int? propertyId, DateOnly? from)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var properties = await _db.Properties.AsNoTracking()
            .Where(p => p.WorkspaceId == workspaceId && p.Rooms.Any(r => r.RoomUnits.Any(u => u.IsActive)))
            .OrderBy(p => p.Name)
            .Select(p => new RoomBoardVm.PropertyOption(p.Id, p.Name, p.Type))
            .ToListAsync();

        var vm = new RoomBoardVm { Properties = properties };
        vm.SelectedPropertyId = properties.Any(p => p.Id == propertyId) ? propertyId : properties.FirstOrDefault()?.Id;
        if (vm.SelectedPropertyId is int pid)
        {
            var start = from ?? DateOnly.FromDateTime(DateTime.Today).AddDays(-2);
            vm.Data = await BuildBoardAsync(workspaceId, pid, start);
        }
        return View(vm);
    }

    /// <summary>A szobatábla adatai egy időszakra (lapozáshoz és a műveletek utáni frissítéshez).</summary>
    [HttpGet]
    public async Task<IActionResult> RoomBoardData(int propertyId, DateOnly from)
    {
        var workspaceId = await _workspace.GetIdAsync();
        var data = await BuildBoardAsync(workspaceId, propertyId, from);
        return data is null ? NotFound() : Json(data);
    }

    /// <summary>Igaz, ha a kérés a szobatábla fetch-hívásából jön — ilyenkor JSON-t adunk redirect helyett.</summary>
    private bool IsFetch => Request.Headers["X-Requested-With"] == "fetch";

    /// <summary>A művelet eredménye: fetch-hívásnál JSON (üzenettel), különben TempData + visszairányítás.</summary>
    private IActionResult Done(string? returnUrl, string? message, string? error = null)
    {
        if (IsFetch) return Json(new { ok = error is null, message, error });
        if (message is not null) TempData["Message"] = message;
        if (error is not null) TempData["Error"] = error;
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action(nameof(Index))!);
    }

    private async Task<object?> BuildBoardAsync(int workspaceId, int propertyId, DateOnly from)
    {
        var property = await _db.Properties.AsNoTracking()
            .Include(p => p.RatePlans).ThenInclude(r => r.OccupancyPrices)
            .Include(p => p.Rooms).ThenInclude(r => r.RoomUnits)
            .Include(p => p.Rooms).ThenInclude(r => r.Beds).ThenInclude(b => b.BedType)
            .Include(p => p.Rooms).ThenInclude(r => r.PriceRule).ThenInclude(r => r!.Items)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == propertyId && p.WorkspaceId == workspaceId);
        if (property is null) return null;

        var to = from.AddDays(BoardDays);
        var currency = property.Currency;
        var types = property.Rooms
            .Where(a => a.IsActive && a.RoomUnits.Any(u => u.IsActive))
            .OrderBy(a => a.Id)
            .ToList();
        var typeIds = types.Select(a => a.Id).ToList();

        var typeData = new List<object>();
        for (var i = 0; i < types.Count; i++)
        {
            var a = types[i];
            var dayPrices = await _engine.DayPricesAsync(a.Id, from, to);
            var prices = Enumerable.Range(0, BoardDays)
                .Select(d => BookingEngine.UnitNightPrice(a, from.AddDays(d), dayPrices))
                .ToList();
            typeData.Add(new { id = a.Id, name = a.Name, color = TypePalette[i % TypePalette.Length], cap = a.MaxGuests, prices });
        }

        var rooms = types
            .SelectMany(a => a.RoomUnits.Where(u => u.IsActive).OrderBy(u => u.SortOrder)
                .Select(u => new { id = u.Id, no = u.Name, typeId = a.Id, floor = FloorOf(u.Name) }))
            .OrderBy(r => r.floor).ThenBy(r => r.no, StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Élő foglalások: az időszakot érintők, plusz az első napon távozók (a takarítás miatt).
        var bookings = await _db.Bookings.AsNoTracking()
            .Where(b => typeIds.Contains(b.ApartmentId)
                        && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed)
                        && b.StartDate < to && from <= b.EndDate)
            .Include(b => b.RoomUnits)
            .OrderBy(b => b.StartDate)
            .ToListAsync();

        var blocks = await _db.CalendarBlocks.AsNoTracking()
            .Where(x => typeIds.Contains(x.ApartmentId) && x.StartDate < to && from < x.EndDate)
            .ToListAsync();

        int Off(DateOnly d) => d.DayNumber - from.DayNumber;

        return new
        {
            propertyId = property.Id,
            propertyName = property.Name,
            from = from.ToString("yyyy-MM-dd"),
            days = BoardDays,
            today = Off(DateOnly.FromDateTime(DateTime.Today)),
            currency = Labels.Of(currency),
            types = typeData,
            rooms,
            bookings = bookings.Select(b => new
            {
                id = b.Id,
                number = b.BookingNumber,
                guest = $"{b.LastName} {b.FirstName}".Trim(),
                typeId = b.ApartmentId,
                from = Off(b.StartDate),
                nights = b.EndDate.DayNumber - b.StartDate.DayNumber,
                adults = b.Adults,
                children = b.Children + b.FreeChildren,
                units = Math.Max(1, b.Units),
                status = b.Status == BookingStatus.Pending ? "pending" : "ok",
                source = Labels.Of(b.Source),
                arrival = b.ArrivalWindow,
                note = b.Note,
                phone = b.Phone,
                price = Labels.FormatMoney(b.TotalPrice + b.TouristTaxAmount, currency),
                rooms = b.RoomUnits.Select(x => x.RoomUnitId).ToList()
            }),
            // Kézi zárolás (Units = 0) a szobatípus minden szobáját lezárja; a külső naptárból
            // jött (iCal) zárolás egy-egy szobát foglal, de nem tudjuk melyiket — csak jelezzük.
            blocks = blocks.Where(x => x.Units <= 0).Select(x => new { typeId = x.ApartmentId, from = Off(x.StartDate), nights = x.EndDate.DayNumber - x.StartDate.DayNumber, note = x.Note }),
            external = blocks.Where(x => x.Units > 0).Select(x => new { typeId = x.ApartmentId, from = Off(x.StartDate), nights = x.EndDate.DayNumber - x.StartDate.DayNumber, units = x.Units, note = x.Note })
        };
    }

    /// <summary>Az emelet a szobaszám százasaiból (101 → 1, 007 → 0); nem számmal kezdődő
    /// szobaszámnál 99 (= „Egyéb szobák”).</summary>
    private static int FloorOf(string roomName)
    {
        var m = LeadingNumber.Match(roomName);
        return m.Success && int.TryParse(m.Value, out var n) ? n / 100 : 99;
    }
}
