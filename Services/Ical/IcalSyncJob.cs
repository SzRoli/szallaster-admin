using foglalas.Data;
using foglalas.Models;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Services.Ical;

/// <summary>
/// A csatorna-naptárak automatikus szinkronja: 12 percenként végigmegy MINDEN partner
/// MINDEN kitöltött iCal címén, letölti a naptárat, és frissíti belőle a zárolásokat.
/// (A csatornák a saját exportjukat is percenkénti–negyedórás ritmusban frissítik, ennél
/// sűrűbben kérdezni felesleges, ritkábban viszont nő a túlfoglalás kockázata.)
///
/// A sorozatosan hibázó címeket ritkábban próbáljuk — egy lejárt vagy elgépelt linkkel
/// nem terheljük 12 percenként a csatornát, de óránként azért újrapróbáljuk, hátha él.
/// </summary>
public class IcalSyncJob : BackgroundService
{
    /// <summary>Két teljes kör közti idő.</summary>
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(12);

    /// <summary>Induláskor ennyit várunk, hogy az app előbb felálljon (migráció, cache).</summary>
    private static readonly TimeSpan StartupDelay = TimeSpan.FromMinutes(1);

    /// <summary>Ennyi egymás utáni hiba után lassítunk a címen.</summary>
    private const int FailuresBeforeBackoff = 5;
    private static readonly TimeSpan BackoffInterval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<IcalSyncJob> _logger;

    public IcalSyncJob(IServiceScopeFactory scopeFactory, ILogger<IcalSyncJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try { await Task.Delay(StartupDelay, stoppingToken); }
        catch (TaskCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                // Egy elszállt kör se állítsa le a folyamatot — a következő kör újrapróbálja.
                _logger.LogError(ex, "Az iCal szinkron köre hibára futott.");
            }

            try { await Task.Delay(Interval, stoppingToken); }
            catch (TaskCanceledException) { }
        }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var ical = scope.ServiceProvider.GetRequiredService<IcalService>();
        var log = scope.ServiceProvider.GetRequiredService<IActivityLogger>();

        var now = DateTime.UtcNow;
        var feeds = await db.IcalFeeds
            .Where(f => f.IsActive && f.Url != "")
            .OrderBy(f => f.LastSyncAtUtc)
            .ToListAsync(ct);

        var due = feeds.Where(f => f.ConsecutiveFailures < FailuresBeforeBackoff
                                   || f.LastSyncAtUtc is null
                                   || f.LastSyncAtUtc <= now - BackoffInterval)
            .ToList();
        if (due.Count == 0) return;

        var ok = 0;
        var failed = 0;
        foreach (var feed in due)
        {
            if (ct.IsCancellationRequested) break;

            var result = await ical.SyncFeedAsync(feed, ct);
            if (result.Ok) ok++; else failed++;

            // Feedenként mentünk: egy hibás sor ne vigye magával a többi eredményét.
            await db.SaveChangesAsync(ct);
        }

        if (failed > 0)
            await log.WarnAsync("IcalSyncJob", "Sync", $"iCal szinkron: {ok} sikeres, {failed} sikertelen naptár.");
        else if (ok > 0)
            _logger.LogInformation("iCal szinkron kész: {Ok} naptár frissítve.", ok);
    }
}
