using foglalas.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>Élő debug-napló: a meglévő LogEntry táblára épül (lásd Services/ActivityLogger.cs) —
/// itt csak egy szűrhető, 3 percenként frissülő admin nézetet adunk hozzá.</summary>
public partial class AdminController
{
    public async Task<IActionResult> Logs(DateTime? from, DateTime? to, int? partnerId, LogLevelKind? level)
    {
        ViewData["From"] = from;
        ViewData["To"] = to;
        ViewData["PartnerId"] = partnerId;
        ViewData["Level"] = level;

        var rows = await QueryLogsAsync(from, to, partnerId, level);
        return View(rows);
    }

    /// <summary>JSON végpont a kliens-oldali 3 perces auto-frissítéshez.</summary>
    public async Task<IActionResult> LogsData(DateTime? from, DateTime? to, int? partnerId, LogLevelKind? level)
    {
        var rows = await QueryLogsAsync(from, to, partnerId, level);
        return Json(rows.Select(l => new
        {
            l.Id,
            Timestamp = l.TimestampUtc.ToLocalTime().ToString("yyyy.MM.dd. HH:mm:ss"),
            Level = l.Level.ToString(),
            l.PartnerId,
            l.Source,
            l.Action,
            l.Message,
            l.RequestPath
        }));
    }

    private async Task<List<LogEntry>> QueryLogsAsync(DateTime? from, DateTime? to, int? partnerId, LogLevelKind? level)
    {
        var fromUtc = from ?? DateTime.UtcNow.AddHours(-24);
        var toUtc = (to ?? DateTime.UtcNow).AddDays(to is null ? 0 : 1);

        var query = _db.LogEntries.AsNoTracking()
            .Where(l => l.TimestampUtc >= fromUtc && l.TimestampUtc < toUtc);
        if (partnerId is not null)
            query = query.Where(l => l.PartnerId == partnerId);
        if (level is not null)
            query = query.Where(l => l.Level == level);

        return await query.OrderByDescending(l => l.TimestampUtc).Take(300).ToListAsync();
    }
}
