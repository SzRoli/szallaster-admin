using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>
/// Egy konkrét, fizikai szoba (pl. „112”) egy szobatípuson (<see cref="Apartment"/>) belül.
/// Szállodánál (és opcionálisan panziónál/vendégháznál) a szobatípus darabszáma ezekből adódik,
/// a foglalásokhoz pedig konkrét szoba rendelhető (<see cref="BookingRoomUnit"/>).
/// A vendég a szobaszámot nem látja — a foglalhatóság továbbra is a típus készletén múlik.
/// </summary>
public class RoomUnit
{
    public int Id { get; set; }

    public int ApartmentId { get; set; }
    public Apartment? Apartment { get; set; }

    /// <summary>A szoba száma / jelölése, a szálláshelyen belül egyedi (pl. „112”, „A3”).</summary>
    [Required, MaxLength(30)]
    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    /// <summary>
    /// Kivezetett szoba: a listából törölték, de korábbi foglaláshoz hozzá volt rendelve, ezért
    /// a rekord megmarad (a régi foglalásnál látszik a szobaszám). Nem számít a darabszámba,
    /// és nem rendelhető új foglaláshoz.
    /// </summary>
    public bool IsActive { get; set; } = true;

    public ICollection<BookingRoomUnit> Bookings { get; set; } = new List<BookingRoomUnit>();
}

/// <summary>Kapcsolótábla: melyik foglaláshoz melyik konkrét szoba tartozik. Egy foglalás
/// annyi szobát kaphat, ahány egységet (<see cref="Booking.Units"/>) foglalt.</summary>
public class BookingRoomUnit
{
    public int BookingId { get; set; }
    public Booking? Booking { get; set; }

    public int RoomUnitId { get; set; }
    public RoomUnit? RoomUnit { get; set; }

    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
}
