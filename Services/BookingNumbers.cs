using System.Security.Cryptography;
using foglalas.Data;
using foglalas.Models;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Services;

/// <summary>
/// A foglalások 6 jegyű, csak számjegyekből álló egyedi azonosítója (pl. 482913) — ezt látja
/// a vendég és a szállásadó az emailekben, a visszaigazoló oldalon és az adminban. Véletlen
/// (nem sorszám), így nem árulja el a foglalások számát és nem találgatható. 100000–999999
/// közötti, tehát sosem kezdődik nullával. Az egyediséget az adatbázis szűrt egyedi indexe
/// is garantálja; itt a kiosztás előtt ellenőrizzük, hogy a szám még szabad-e.
/// A duplikált szolgáltatás a foglalas és a szallaster_admin projektben is megvan — ha
/// módosítod, a másikat is igazítsd.
/// </summary>
public static class BookingNumbers
{
    public const int Min = 100000;
    public const int MaxExclusive = 1000000;

    /// <summary>Kioszt egy-egy szabad azonosítót a még számozatlan foglalásoknak.</summary>
    public static async Task AssignAsync(AppDbContext db, IReadOnlyCollection<Booking> bookings, CancellationToken ct = default)
    {
        var usedInBatch = new HashSet<string>();
        foreach (var booking in bookings)
        {
            if (!string.IsNullOrEmpty(booking.BookingNumber)) continue;
            for (var attempt = 0; ; attempt++)
            {
                if (attempt > 50) throw new InvalidOperationException("Nem sikerült szabad foglalási azonosítót találni.");
                var candidate = RandomNumberGenerator.GetInt32(Min, MaxExclusive).ToString();
                if (!usedInBatch.Add(candidate)) continue;
                var taken = await db.Bookings.AsNoTracking().AnyAsync(b => b.BookingNumber == candidate, ct);
                if (taken) continue;
                booking.BookingNumber = candidate;
                break;
            }
        }
    }
}
