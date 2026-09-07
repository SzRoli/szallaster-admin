using foglalas.Data;
using foglalas.Models;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Services;

/// <summary>
/// Időszakosan átnézi a jóváhagyott, már lezárult tartózkodású foglalásokat, és
/// akikre még nem küldtünk értékelés-kérő emailt, azoknak generál egy egyedi tokent
/// és kiküldi a linket. Csak Confirmed státuszú foglalásra megy ki a pillanatban,
/// amikor a job lefut — ha egy foglalást a check-out után visszamondanak (Cancelled),
/// arra a ReviewRequestSentAtUtc null marad, tehát nem is kap linket, és a token
/// hiányában a vendégoldali értékelő-oldal sem engedi be.
/// </summary>
public class ReviewRequestJob : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    public ReviewRequestJob(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await RunOnceAsync(stoppingToken);
            try { await Task.Delay(Interval, stoppingToken); }
            catch (TaskCanceledException) { }
        }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var mailer = scope.ServiceProvider.GetRequiredService<BookingMailer>();
        var log = scope.ServiceProvider.GetRequiredService<IActivityLogger>();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var due = await db.Bookings
            .Where(b => b.Status == BookingStatus.Confirmed
                        && b.EndDate <= today
                        && b.ReviewRequestSentAtUtc == null
                        // Ha a munkaterület kikapcsolta az értékeléseket, ne küldjünk linket —
                        // de a küldést se jelöljük megtörténtnek, hátha később visszakapcsolja.
                        && b.Workspace!.ReviewsEnabled)
            .Include(b => b.Apartment).ThenInclude(a => a!.AvailabilityRule)
            .Include(b => b.Apartment).ThenInclude(a => a!.Property).ThenInclude(p => p!.HostUnit)
            .Include(b => b.Workspace)
            .ToListAsync(ct);

        foreach (var booking in due)
        {
            booking.ReviewToken = Guid.NewGuid().ToString("N");
            booking.ReviewRequestSentAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);

            try
            {
                await mailer.SendAsync(booking, EmailTemplateType.ReviewRequest);
                await log.InfoAsync("ReviewRequestJob", "Send", $"Értékelés-kérő email kiküldve: foglalás #{booking.Id}.");
            }
            catch (Exception ex)
            {
                await log.ErrorAsync("ReviewRequestJob", "SendFailed",
                    $"Értékelés-kérő email küldése sikertelen (foglalás #{booking.Id}): {ex.Message}", ex);
            }
        }
    }
}
