using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>A legutóbbi iCal letöltés eredménye.</summary>
public enum IcalSyncStatus
{
    /// <summary>Még nem futott le egyszer sem.</summary>
    Pending = 0,

    /// <summary>Sikeres letöltés és feldolgozás.</summary>
    Ok = 1,

    /// <summary>Nem sikerült letölteni vagy értelmezni a naptárat.</summary>
    Failed = 2
}

/// <summary>
/// Egy külső naptár (Booking.com, Szállás.hu, Airbnb...) iCal címe EGY foglalható
/// egységhez. A partner a csatorna extranetjéből másolja ide az .ics linket; a
/// háttérfolyamat (IcalSyncJob) 12 percenként letölti, és az eseményekből
/// CalendarBlock zárolásokat készít — így a külső foglalás nálunk is lefoglalja
/// a naptárt.
///
/// A másik irány (a MI naptárunk kifelé) nem itt él: azt az Apartment.IcalToken-ből
/// képzett publikus /ical/{token}.ics cím adja, ami magától létrejön minden egységre.
/// </summary>
public class IcalFeed
{
    public int Id { get; set; }

    public int WorkspaceId { get; set; }
    public Workspace? Workspace { get; set; }

    /// <summary>Melyik foglalható egység (szoba/apartman) naptáráról van szó.</summary>
    public int ApartmentId { get; set; }
    public Apartment? Apartment { get; set; }

    /// <summary>Melyik csatornáról érkezik (a megjelenítéshez és a naplóhoz).</summary>
    public ChannelType Channel { get; set; } = ChannelType.BookingCom;

    /// <summary>Egyéb csatornánál a partner által adott név (pl. "Szobakiado.hu").</summary>
    [MaxLength(100)]
    public string? Label { get; set; }

    /// <summary>A csatornától kapott .ics cím.</summary>
    [Required, MaxLength(1000)]
    public string Url { get; set; } = string.Empty;

    /// <summary>Kikapcsolva a szinkron átmenetileg szünetel, de a cím megmarad.</summary>
    public bool IsActive { get; set; } = true;

    // --- A legutóbbi futás eredménye (a partner és az admin felületen is látszik) ---
    public DateTime? LastSyncAtUtc { get; set; }
    public DateTime? LastSuccessAtUtc { get; set; }
    public IcalSyncStatus LastStatus { get; set; } = IcalSyncStatus.Pending;

    /// <summary>Hibaüzenet a legutóbbi sikertelen futásból (a partnernek is megmutatjuk).</summary>
    [MaxLength(500)]
    public string? LastError { get; set; }

    /// <summary>Hány érvényes (jövőbeli) eseményt hozott a legutóbbi sikeres futás.</summary>
    public int LastEventCount { get; set; }

    /// <summary>Egymás utáni sikertelen futások száma — sok hiba után a cím valószínűleg lejárt.</summary>
    public int ConsecutiveFailures { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Az ebből a naptárból importált zárolások.</summary>
    public ICollection<CalendarBlock> Blocks { get; set; } = new List<CalendarBlock>();

    /// <summary>A csatorna neve a felületre (egyéb csatornánál a partner címkéje).</summary>
    public string DisplayName => Channel == ChannelType.Other && !string.IsNullOrWhiteSpace(Label)
        ? Label!
        : Services.Labels.Of(Channel);
}
