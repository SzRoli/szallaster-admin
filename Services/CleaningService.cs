using System.Security.Cryptography;
using foglalas.Data;
using foglalas.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace foglalas.Services;

/// <summary>
/// A takarítói naptár mögötti logika.
///
/// Minden foglalható egység kap egy titkos, kitalálhatatlan tokent (Apartment.CleanerToken),
/// amiből a /takaritas/{token} cím áll. Ezt a linket adja tovább a partner a takarítójának:
/// bejelentkezés nélkül elérhető, és SZÁNDÉKOSAN csak a takarítási időpontokat mutatja —
/// vendégnevet, elérhetőséget, árat nem. Ugyanez a link megy ki emailben is a takarítás előtt.
///
/// A feladatok nem külön táblában élnek: minden jóváhagyott foglalásból egy takarítási
/// idősáv SZÁMÍTÓDIK (BookingEngine.CleaningWindow). Így nincs mit szinkronban tartani —
/// ha a foglalás lemondásra kerül, a feladat magától eltűnik.
/// </summary>
public class CleaningService
{
    private readonly AppDbContext _db;
    private readonly AppOptions _app;

    public CleaningService(AppDbContext db, IOptions<AppOptions> app)
    {
        _db = db;
        _app = app.Value;
    }

    /// <summary>A hiányzó takarító-tokenek pótlása — a partnernek semmit nem kell hozzá bekapcsolnia.</summary>
    public async Task EnsureTokensAsync(IEnumerable<Apartment> apartments)
    {
        var missing = apartments.Where(a => string.IsNullOrWhiteSpace(a.CleanerToken)).ToList();
        if (missing.Count == 0) return;

        foreach (var apartment in missing)
            apartment.CleanerToken = NewToken();

        await _db.SaveChangesAsync();
    }

    /// <summary>Kriptográfiailag véletlen, 32 hexa karakteres token (kitalálhatatlan cím).</summary>
    public static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

    /// <summary>
    /// A takarító naptárának teljes címe. Az alap-cím az App:AdminBaseUrl beállításból jön,
    /// hogy a háttérfolyamat (email) és a felület ugyanazt a linket adja.
    /// </summary>
    public string BoardUrl(string? token, HttpRequest? request = null)
    {
        if (string.IsNullOrWhiteSpace(token)) return string.Empty;

        var baseUrl = (string.IsNullOrWhiteSpace(_app.AdminBaseUrl)
                ? (request is null ? string.Empty : $"{request.Scheme}://{request.Host}")
                : _app.AdminBaseUrl)
            .TrimEnd('/');

        return $"{baseUrl}/takaritas/{token}";
    }

    /// <summary>
    /// Egy egység takarítási feladatai a megadott idősávban. A szűrés a foglalás dátumaira megy
    /// (ott van index), a pontos idősávot utána számoljuk — ezért kérünk le egy nap ráhagyást
    /// mindkét irányban, hogy az éjszakába nyúló takarítás se essen ki.
    /// </summary>
    public async Task<List<CleaningTask>> TasksAsync(Apartment apartment, DateOnly from, DateOnly to)
    {
        var bookings = await _db.Bookings.AsNoTracking()
            .Where(b => b.ApartmentId == apartment.Id
                        && b.Status == BookingStatus.Confirmed
                        && b.EndDate >= from.AddDays(-1)
                        && b.StartDate <= to.AddDays(1))
            .OrderBy(b => b.StartDate)
            .ToListAsync();

        return BuildTasks(apartment, bookings)
            .Where(t => t.Date >= from && t.Date < to)
            .OrderBy(t => t.Start)
            .ToList();
    }

    /// <summary>Foglalásokból takarítási feladatok — a nézet és az email is ezt használja.</summary>
    public static List<CleaningTask> BuildTasks(Apartment apartment, IEnumerable<Booking> bookings)
    {
        var list = bookings.ToList();
        var arrivals = list.Select(b => b.StartDate).ToHashSet();
        var departures = list.Select(b => b.EndDate).ToHashSet();

        return list.Select(b => BuildTask(apartment, b, arrivals, departures)).ToList();
    }

    /// <summary>Egyetlen foglalás takarítási feladata (az email is ezt állítja össze).</summary>
    public static CleaningTask BuildTask(Apartment apartment, Booking booking,
        HashSet<DateOnly>? arrivals = null, HashSet<DateOnly>? departures = null)
    {
        var (start, end) = BookingEngine.CleaningWindow(booking, apartment);

        // Szoros fordulás: aznap távozik is valaki és érkezik is valaki. A takarítónak ez a
        // legfontosabb információ, mert ott nincs csúszási lehetőség.
        var turnoverDay = booking.CleaningTiming == CleaningTiming.AfterCheckOut
            ? booking.EndDate
            : booking.StartDate;

        return new CleaningTask
        {
            BookingId = booking.Id,
            Start = start,
            End = end,
            Timing = booking.CleaningTiming,
            UnitName = apartment.Name,
            PropertyName = apartment.Property?.Name ?? apartment.Name,
            Address = FormatAddress(apartment),
            Guests = booking.Adults + booking.Children,
            StayStart = booking.StartDate,
            StayEnd = booking.EndDate,
            SameDayTurnover = arrivals is not null && departures is not null
                              && arrivals.Contains(turnoverDay) && departures.Contains(turnoverDay)
        };
    }

    /// <summary>A szállás címe egy sorban — a szoba saját címe, ha van, különben a szálláshelyé.</summary>
    public static string? FormatAddress(Apartment apartment)
    {
        static string? Pick(string? unit, string? property) =>
            string.IsNullOrWhiteSpace(unit) ? property : unit;

        var parts = new[]
        {
            Pick(apartment.Zip, apartment.Property?.Zip),
            Pick(apartment.City, apartment.Property?.City),
            Pick(apartment.Street, apartment.Property?.Street)
        }.Where(p => !string.IsNullOrWhiteSpace(p));

        var text = string.Join(" ", parts).Trim();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }
}
