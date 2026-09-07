using foglalas.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>
/// Admin analitika: látogatottság/API-hívás statisztika a PageViews táblából (lásd
/// Middleware/PageViewTrackingMiddleware.cs), grafikonokkal, "ki néz most" élő nézettel és
/// partnerenkénti hét×óra heatmappel.
/// </summary>
public partial class AdminController
{
    private const int OnlineWindowMinutes = 2;

    public async Task<IActionResult> Analytics(DateTime? from, DateTime? to, int? partnerId, ViewKind? kind)
    {
        var fromUtc = (from ?? DateTime.UtcNow.AddDays(-7)).Date;
        var toUtc = (to ?? DateTime.UtcNow).Date.AddDays(1);

        var baseQuery = _db.PageViews.AsNoTracking()
            .Where(v => v.TimestampUtc >= fromUtc && v.TimestampUtc < toUtc);
        if (partnerId is not null)
            baseQuery = baseQuery.Where(v => v.PartnerId == partnerId || v.TargetPartnerId == partnerId);
        if (kind is not null)
            baseQuery = baseQuery.Where(v => v.Kind == kind);

        var totalViews = await baseQuery.CountAsync();
        var uniqueVisitors = await baseQuery.Select(v => v.VisitorId).Distinct().CountAsync();

        var onlineSince = DateTime.UtcNow.AddMinutes(-OnlineWindowMinutes);
        var onlineCount = await _db.PageViews.AsNoTracking()
            .Where(v => v.TimestampUtc >= onlineSince)
            .Select(v => v.VisitorId).Distinct().CountAsync();

        // Napi bontású trend — materializálás után csoportosítva (dátum-számítás miatt), a Reports/ReportsController mintáját követve.
        var dailyRaw = await baseQuery.Select(v => v.TimestampUtc).ToListAsync();
        var trend = dailyRaw
            .GroupBy(t => t.ToLocalTime().Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .OrderBy(x => x.Date)
            .ToList();

        // Anonim bontás: érdeklődő (login/regisztráció) vs vendég (partnerenként).
        var leadCount = await baseQuery.CountAsync(v => v.VisitorKind == VisitorKind.AnonymousLead);
        var guestByPartner = await baseQuery
            .Where(v => v.VisitorKind == VisitorKind.AnonymousGuest && v.TargetPartnerId != null)
            .GroupBy(v => v.TargetPartnerId)
            .Select(g => new { PartnerId = g.Key!.Value, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(10)
            .ToListAsync();
        var guestPartnerNames = await _db.Partners.AsNoTracking()
            .Where(p => guestByPartner.Select(g => g.PartnerId).Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.DisplayName ?? p.Email);

        var recent = await baseQuery
            .OrderByDescending(v => v.TimestampUtc)
            .Take(150)
            .ToListAsync();
        var recentPartnerIds = recent.Where(v => v.PartnerId != null).Select(v => v.PartnerId!.Value).Distinct().ToList();
        var recentPartnerNames = await _db.Partners.AsNoTracking()
            .Where(p => recentPartnerIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.DisplayName ?? p.Email);

        var allPartners = await _db.Partners.AsNoTracking()
            .OrderBy(p => p.Email)
            .Select(p => new { p.Id, Name = p.DisplayName ?? p.Email })
            .ToListAsync();

        var vm = new AdminAnalyticsVm
        {
            From = fromUtc,
            To = to ?? DateTime.UtcNow.Date,
            PartnerId = partnerId,
            Kind = kind,
            TotalViews = totalViews,
            UniqueVisitors = uniqueVisitors,
            OnlineNow = onlineCount,
            TrendLabels = trend.Select(x => x.Date.ToString("MM.dd.")).ToList(),
            TrendCounts = trend.Select(x => x.Count).ToList(),
            AnonymousLeadCount = leadCount,
            GuestByPartner = guestByPartner.Select(g => (guestPartnerNames.GetValueOrDefault(g.PartnerId, $"#{g.PartnerId}"), g.Count)).ToList(),
            Recent = recent,
            RecentPartnerNames = recentPartnerNames,
            AllPartners = allPartners.Select(p => (p.Id, p.Name)).ToList()
        };

        return View(vm);
    }

    /// <summary>JSON: kik aktívak most (utolsó 2 percben járt valamelyik oldalon).</summary>
    public async Task<IActionResult> AnalyticsLive()
    {
        var since = DateTime.UtcNow.AddMinutes(-OnlineWindowMinutes);
        var rows = await _db.PageViews.AsNoTracking()
            .Where(v => v.TimestampUtc >= since)
            .OrderByDescending(v => v.TimestampUtc)
            .ToListAsync();

        var latestPerVisitor = rows.GroupBy(v => v.VisitorId).Select(g => g.First()).ToList();
        var partnerIds = latestPerVisitor.Where(v => v.PartnerId != null).Select(v => v.PartnerId!.Value).Distinct().ToList();
        var names = await _db.Partners.AsNoTracking()
            .Where(p => partnerIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.DisplayName ?? p.Email);

        var result = latestPerVisitor
            .OrderByDescending(v => v.TimestampUtc)
            .Select(v => new
            {
                who = v.PartnerId is not null
                    ? names.GetValueOrDefault(v.PartnerId.Value, $"Partner #{v.PartnerId}")
                    : v.VisitorKind switch
                    {
                        VisitorKind.AnonymousLead => "Anonim (érdeklődő)",
                        VisitorKind.AnonymousGuest => "Anonim (vendég)",
                        _ => "Anonim"
                    },
                path = v.Path,
                lastSeen = v.TimestampUtc.ToLocalTime().ToString("HH:mm:ss")
            });

        return Json(result);
    }

    /// <summary>JSON: hét×óra mátrix (hétfő=0..vasárnap=6, óra 0-23) egy partner PageView-jaiból.</summary>
    public async Task<IActionResult> AnalyticsHeatmap(int partnerId, DateTime? from, DateTime? to)
    {
        var fromUtc = (from ?? DateTime.UtcNow.AddDays(-90)).Date;
        var toUtc = (to ?? DateTime.UtcNow).Date.AddDays(1);

        var timestamps = await _db.PageViews.AsNoTracking()
            .Where(v => v.PartnerId == partnerId && v.TimestampUtc >= fromUtc && v.TimestampUtc < toUtc)
            .Select(v => v.TimestampUtc)
            .ToListAsync();

        var grid = new int[7, 24];
        foreach (var ts in timestamps)
        {
            var local = ts.ToLocalTime();
            var weekday = ((int)local.DayOfWeek + 6) % 7; // hétfő=0 .. vasárnap=6
            grid[weekday, local.Hour]++;
        }

        var cells = new List<int[]>();
        for (var d = 0; d < 7; d++)
            for (var h = 0; h < 24; h++)
                cells.Add(new[] { d, h, grid[d, h] });

        return Json(cells);
    }

    /// <summary>JSON: egy adott partner adott napszaki (hét×óra cella) oldalmegnyitásai — drill-down.</summary>
    public async Task<IActionResult> AnalyticsHeatmapCell(int partnerId, int weekday, int hour, DateTime? from, DateTime? to)
    {
        var fromUtc = (from ?? DateTime.UtcNow.AddDays(-90)).Date;
        var toUtc = (to ?? DateTime.UtcNow).Date.AddDays(1);

        var rows = await _db.PageViews.AsNoTracking()
            .Where(v => v.PartnerId == partnerId && v.TimestampUtc >= fromUtc && v.TimestampUtc < toUtc)
            .OrderByDescending(v => v.TimestampUtc)
            .Select(v => new { v.TimestampUtc, v.Controller, v.Action, v.Path })
            .ToListAsync();

        var matching = rows
            .Where(v =>
            {
                var local = v.TimestampUtc.ToLocalTime();
                return ((int)local.DayOfWeek + 6) % 7 == weekday && local.Hour == hour;
            })
            .Take(100)
            .Select(v => new
            {
                timestamp = v.TimestampUtc.ToLocalTime().ToString("yyyy.MM.dd. HH:mm:ss"),
                v.Controller,
                v.Action,
                v.Path
            });

        return Json(matching);
    }
}

public class AdminAnalyticsVm
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public int? PartnerId { get; set; }
    public ViewKind? Kind { get; set; }

    public int TotalViews { get; set; }
    public int UniqueVisitors { get; set; }
    public int OnlineNow { get; set; }

    public List<string> TrendLabels { get; set; } = new();
    public List<int> TrendCounts { get; set; } = new();

    public int AnonymousLeadCount { get; set; }
    public List<(string Name, int Count)> GuestByPartner { get; set; } = new();

    public List<PageView> Recent { get; set; } = new();
    public Dictionary<int, string> RecentPartnerNames { get; set; } = new();

    public List<(int Id, string Name)> AllPartners { get; set; } = new();
}
