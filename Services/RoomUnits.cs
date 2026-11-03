using System.Text.RegularExpressions;
using foglalas.Data;
using foglalas.Models;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Services;

/// <summary>
/// Szobaszámok (<see cref="RoomUnit"/>) kezelése: a partner által beírt lista feldolgozása
/// („101-108, 201”), visszaírása tömör formába és a szobatípushoz tartozó rekordok szinkronja.
/// </summary>
public static class RoomUnits
{
    public const int MaxNameLength = 30;
    public const int MaxRoomsPerType = 500;

    private static readonly Regex Range = new(@"^(\d+)\s*-\s*(\d+)$", RegexOptions.Compiled);

    /// <summary>
    /// A beírt lista szobaszámokra bontva. Elválasztó: vessző, pontosvessző vagy sortörés;
    /// a „101-108” forma a teljes tartományt jelenti. Hiba esetén <paramref name="error"/> kitöltött.
    /// </summary>
    public static List<string> Parse(string? input, out string? error)
    {
        error = null;
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(input)) return result;

        foreach (var raw in input.Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var token = raw.Trim();
            if (token.Length == 0) continue;

            var names = new List<string>();
            var m = Range.Match(token);
            if (m.Success && int.TryParse(m.Groups[1].Value, out var from) && int.TryParse(m.Groups[2].Value, out var to))
            {
                if (to < from) { error = $"Hibás tartomány: „{token}” — a második szám legyen a nagyobb."; return new(); }
                if (to - from >= MaxRoomsPerType) { error = $"Túl nagy tartomány: „{token}”."; return new(); }
                for (var n = from; n <= to; n++) names.Add(n.ToString());
            }
            else
            {
                if (token.Length > MaxNameLength) { error = $"Túl hosszú szobaszám: „{token}” (legfeljebb {MaxNameLength} karakter)."; return new(); }
                names.Add(token);
            }

            foreach (var name in names)
            {
                if (!seen.Add(name)) { error = $"A(z) „{name}” szobaszám többször szerepel."; return new(); }
                result.Add(name);
            }
            if (result.Count > MaxRoomsPerType) { error = $"Egy szobatípushoz legfeljebb {MaxRoomsPerType} szoba adható meg."; return new(); }
        }
        return result;
    }

    /// <summary>A szobaszámok tömör, szerkeszthető formában: az egymást követő számok
    /// tartománnyá vonódnak össze („101-108, 201, A3”).</summary>
    public static string Format(IEnumerable<string> names)
    {
        var parts = new List<string>();
        int? runStart = null, prev = null;

        void Flush()
        {
            if (runStart is int s && prev is int p) parts.Add(s == p ? s.ToString() : p == s + 1 ? $"{s}, {p}" : $"{s}-{p}");
            runStart = prev = null;
        }

        foreach (var name in names)
        {
            // Csak a vezető nulla nélküli egész számok vonhatók össze (a „007” maradjon „007”).
            var isPlain = int.TryParse(name, out var n) && n >= 0 && n.ToString() == name;
            if (isPlain && prev is int p && n == p + 1) { prev = n; continue; }
            Flush();
            if (isPlain) runStart = prev = n;
            else parts.Add(name);
        }
        Flush();
        return string.Join(", ", parts);
    }

    /// <summary>Egy szobatípus aktív szobaszámai tömör formában (a szerkesztő mezőkbe).</summary>
    public static string FormatActive(Apartment room) =>
        Format(room.RoomUnits.Where(r => r.IsActive).OrderBy(r => r.SortOrder).Select(r => r.Name));

    /// <summary>
    /// A szobatípus szobáinak szinkronja a megadott listára: a meglévők megmaradnak (sorrend
    /// frissül), az újak létrejönnek, a kimaradók törlődnek — vagy ha korábban foglaláshoz voltak
    /// rendelve, csak kivezetődnek (a régi foglalásnál látszódjon a szobaszám). Ha a lista nem
    /// üres, a típus darabszáma a szobák száma lesz. Mentést (SaveChanges) nem végez.
    /// </summary>
    public static async Task SyncAsync(AppDbContext db, Apartment room, IReadOnlyList<string> names)
    {
        var existing = room.Id == 0
            ? new List<RoomUnit>()
            : await db.RoomUnits.Where(r => r.ApartmentId == room.Id).ToListAsync();
        var byName = existing.GroupBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(r => r.IsActive).First(), StringComparer.OrdinalIgnoreCase);

        var kept = new HashSet<int>();
        for (var i = 0; i < names.Count; i++)
        {
            if (byName.TryGetValue(names[i], out var unit))
            {
                unit.Name = names[i];
                unit.SortOrder = i;
                unit.IsActive = true;
                kept.Add(unit.Id);
            }
            else
            {
                db.RoomUnits.Add(new RoomUnit { Apartment = room, Name = names[i], SortOrder = i });
            }
        }

        var removed = existing.Where(r => !kept.Contains(r.Id)).ToList();
        if (removed.Count > 0)
        {
            var removedIds = removed.Select(r => r.Id).ToList();
            var assigned = (await db.BookingRoomUnits
                .Where(x => removedIds.Contains(x.RoomUnitId))
                .Select(x => x.RoomUnitId).Distinct().ToListAsync()).ToHashSet();
            foreach (var unit in removed)
            {
                if (assigned.Contains(unit.Id)) unit.IsActive = false;
                else db.RoomUnits.Remove(unit);
            }
        }

        if (names.Count > 0) room.UnitCount = names.Count;
    }

    /// <summary>A szobatípusok szobáihoz tartozó foglalás-hozzárendelések törlése — a
    /// szobatípus törlése előtt kell (a kapcsolótábla FK-ja a DB-ben NO ACTION).</summary>
    public static Task DeleteAssignmentsAsync(AppDbContext db, IReadOnlyCollection<int> apartmentIds) =>
        db.BookingRoomUnits.Where(x => apartmentIds.Contains(x.RoomUnit!.ApartmentId)).ExecuteDeleteAsync();
}

/// <summary>
/// Konkrét szobák foglaláshoz rendelése. Egy szoba egy időszakra csak egy élő foglaláshoz
/// tartozhat (függő, jóváhagyott, vagy még érvényes fizetési foglalás); a lemondott, elutasított
/// és lejárt foglalások hozzárendelése nem foglal szobát, ezért azokat nem kell külön törölni.
/// </summary>
public class RoomAssignmentService
{
    private readonly AppDbContext _db;

    public RoomAssignmentService(AppDbContext db) => _db = db;

    /// <summary>Az automatikus kiosztás eredménye.</summary>
    /// <param name="HasRooms">Van-e a szobatípushoz egyáltalán szobaszám.</param>
    /// <param name="Assigned">A most kiosztott szobák száma szerint.</param>
    /// <param name="Missing">Hány szobát nem sikerült kiosztani (nem volt szabad).</param>
    public sealed record AutoAssignResult(bool HasRooms, List<string> Assigned, int Missing);

    /// <summary>
    /// Foglalásonként a hozzárendelhető szobák: a típus aktív szobái, amelyek a foglalás
    /// időszakában nincsenek másik élő foglaláshoz rendelve (a foglalás saját szobái benne vannak).
    /// </summary>
    public async Task<Dictionary<int, List<RoomUnit>>> FreeRoomsForAsync(int apartmentId, IReadOnlyCollection<Booking> bookings)
    {
        var result = bookings.ToDictionary(b => b.Id, _ => new List<RoomUnit>());
        if (bookings.Count == 0) return result;

        var rooms = await _db.RoomUnits.AsNoTracking()
            .Where(r => r.ApartmentId == apartmentId && r.IsActive)
            .OrderBy(r => r.SortOrder)
            .ToListAsync();
        if (rooms.Count == 0) return result;

        var from = bookings.Min(b => b.StartDate);
        var to = bookings.Max(b => b.EndDate);
        var now = DateTime.UtcNow;
        var taken = await _db.BookingRoomUnits.AsNoTracking()
            .Where(x => x.RoomUnit!.ApartmentId == apartmentId
                        && x.Booking!.StartDate < to && from < x.Booking.EndDate
                        && (x.Booking.Status == BookingStatus.Pending || x.Booking.Status == BookingStatus.Confirmed
                            || (x.Booking.Status == BookingStatus.AwaitingPayment && x.Booking.HoldExpiresAtUtc > now)))
            .Select(x => new { x.BookingId, x.RoomUnitId, x.Booking!.StartDate, x.Booking.EndDate })
            .ToListAsync();

        foreach (var b in bookings)
        {
            var busy = taken
                .Where(t => t.BookingId != b.Id && t.StartDate < b.EndDate && b.StartDate < t.EndDate)
                .Select(t => t.RoomUnitId)
                .ToHashSet();
            result[b.Id] = rooms.Where(r => !busy.Contains(r.Id)).ToList();
        }
        return result;
    }

    /// <summary>
    /// A még hiányzó szobák kiosztása (a foglalt egységek számáig), a sorrendben első szabad
    /// szobákkal. A már kiosztott szobákhoz nem nyúl. Mentést (SaveChanges) nem végez.
    /// </summary>
    public async Task<AutoAssignResult> AutoAssignAsync(Booking booking)
    {
        var hasRooms = await _db.RoomUnits.AnyAsync(r => r.ApartmentId == booking.ApartmentId && r.IsActive);
        if (!hasRooms) return new AutoAssignResult(false, new(), 0);

        var current = await _db.BookingRoomUnits
            .Where(x => x.BookingId == booking.Id)
            .Select(x => x.RoomUnitId)
            .ToListAsync();
        var need = Math.Max(1, booking.Units) - current.Count;
        if (need <= 0) return new AutoAssignResult(true, new(), 0);

        var free = (await FreeRoomsForAsync(booking.ApartmentId, new[] { booking }))[booking.Id]
            .Where(r => !current.Contains(r.Id))
            .Take(need)
            .ToList();
        foreach (var room in free)
            _db.BookingRoomUnits.Add(new BookingRoomUnit { BookingId = booking.Id, RoomUnitId = room.Id });

        return new AutoAssignResult(true, free.Select(r => r.Name).ToList(), need - free.Count);
    }

    /// <summary>
    /// A foglalás szobáinak kézi beállítása (a teljes lista cseréje). Hibaüzenetet ad vissza, ha
    /// túl sok szobát választottak, vagy valamelyik az időszakban már másik foglalásé.
    /// Mentést (SaveChanges) nem végez.
    /// </summary>
    public async Task<string?> AssignAsync(Booking booking, IEnumerable<int> roomUnitIds)
    {
        var ids = roomUnitIds.Where(id => id > 0).Distinct().ToList();
        var max = Math.Max(1, booking.Units);
        if (ids.Count > max)
            return $"Ehhez a foglaláshoz legfeljebb {max} szoba rendelhető.";

        var free = (await FreeRoomsForAsync(booking.ApartmentId, new[] { booking }))[booking.Id]
            .Select(r => r.Id)
            .ToHashSet();
        if (ids.Any(id => !free.Contains(id)))
            return "A kiválasztott szoba ebben az időszakban már egy másik foglalásé, vagy nem ehhez a szobatípushoz tartozik.";

        var existing = await _db.BookingRoomUnits.Where(x => x.BookingId == booking.Id).ToListAsync();
        _db.BookingRoomUnits.RemoveRange(existing.Where(x => !ids.Contains(x.RoomUnitId)));
        foreach (var id in ids.Where(id => existing.All(x => x.RoomUnitId != id)))
            _db.BookingRoomUnits.Add(new BookingRoomUnit { BookingId = booking.Id, RoomUnitId = id });
        return null;
    }
}
