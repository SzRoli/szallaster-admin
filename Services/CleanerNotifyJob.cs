using foglalas.Data;
using foglalas.Models;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Services;

/// <summary>
/// A takarítási emlékeztetőket küldi ki: a naptár-szabályban beállított idővel (alapból
/// 2 órával) a takarítás KEZDETE előtt levelet küld a takarítónak, benne a saját, tokenes
/// naptár-linkjével.
///
/// Nincs külön ütemezés-tábla: minden jóváhagyott foglalásból számítjuk a takarítás
/// idősávját, és a Booking.CleanerNotifiedAtUtc jelzi, hogy arra a foglalásra már ment
/// levél. Így ha egy foglalást lemondanak vagy átírnak, nem marad "beragadt" értesítés.
///
/// A már LEZAJLOTT takarításra nem küldünk utólag emailt (pl. ha a szolgáltatás állt egy
/// napig) — az csak zavart okozna a takarítónak.
/// </summary>
public class CleanerNotifyJob : BackgroundService
{
    /// <summary>Öt percenként fut: a 2 órás előjelzéshez ez bőven elég pontos, és nem terheli az adatbázist.</summary>
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    /// <summary>A legnagyobb megengedett előjelzés (7 nap) — ennyivel nézünk előre a lekérdezésben.</summary>
    private const int MaxLeadDays = 8;

    private readonly IServiceScopeFactory _scopeFactory;

    public CleanerNotifyJob(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await RunOnceAsync(stoppingToken); }
            catch (Exception ex) { await LogFailureAsync(ex); }

            try { await Task.Delay(Interval, stoppingToken); }
            catch (TaskCanceledException) { }
        }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var mailer = scope.ServiceProvider.GetRequiredService<BookingMailer>();
        var cleaning = scope.ServiceProvider.GetRequiredService<CleaningService>();
        var log = scope.ServiceProvider.GetRequiredService<IActivityLogger>();

        var today = DateOnly.FromDateTime(DateTime.Today);

        // Dátum szerint szűkítünk (arra van index), a pontos idősávot utána számoljuk.
        var candidates = await db.Bookings
            .Where(b => b.Status == BookingStatus.Confirmed
                        && b.CleanerNotifiedAtUtc == null
                        && b.EndDate >= today.AddDays(-1)
                        && b.StartDate <= today.AddDays(MaxLeadDays))
            .Include(b => b.Apartment).ThenInclude(a => a!.AvailabilityRule)
            .Include(b => b.Apartment).ThenInclude(a => a!.Property).ThenInclude(p => p!.HostUnit)
            .Include(b => b.Workspace)
            .ToListAsync(ct);

        var now = DateTime.Now;

        foreach (var booking in candidates)
        {
            var apartment = booking.Apartment;
            var property = apartment?.Property;
            if (apartment is null || property is null) continue;

            var email = property.CleanerEmail?.Trim();
            if (string.IsNullOrWhiteSpace(email) || property.CleanerNotifyMinutesBefore <= 0) continue;

            var (start, end) = BookingEngine.CleaningWindow(booking, apartment);

            // Még nem esedékes, vagy már le is zajlott — egyik esetben sem küldünk.
            if (now < start.AddMinutes(-property.CleanerNotifyMinutesBefore)) continue;
            if (now > end) continue;

            // A levélben szereplő naptár-link tokenje itt is létrejöhet, ha az egység
            // még sosem járt a Takarítás oldalon.
            await cleaning.EnsureTokensAsync(new[] { apartment });

            // Előbb jelöljük megküldöttnek: ha az SMTP hibázik, egy elakadt levél miatt
            // ne induljon újra minden körben ugyanaz a küldés.
            booking.CleanerNotifiedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);

            try
            {
                var task = CleaningService.BuildTask(apartment, booking);
                await mailer.SendCleaningReminderAsync(booking, apartment, task, email);
                await log.InfoAsync("CleanerNotifyJob", "Send",
                    $"Takarítási emlékeztető kiküldve: foglalás #{booking.Id}, takarítás {task.Start:yyyy.MM.dd. HH:mm}.");
            }
            catch (Exception ex)
            {
                await log.ErrorAsync("CleanerNotifyJob", "SendFailed",
                    $"Takarítási emlékeztető küldése sikertelen (foglalás #{booking.Id}): {ex.Message}", ex);
            }
        }
    }

    private async Task LogFailureAsync(Exception ex)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var log = scope.ServiceProvider.GetRequiredService<IActivityLogger>();
            await log.ErrorAsync("CleanerNotifyJob", "RunFailed", $"A takarítási emlékeztető futása hibára futott: {ex.Message}", ex);
        }
        catch
        {
            // A naplózás hibája nem viheti el a háttérfolyamatot.
        }
    }
}
