using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>Mikorra essen a takarítás egy foglaláshoz képest.</summary>
public enum CleaningTiming
{
    /// <summary>A vendég ÉRKEZÉSE előtt (a check-in időpontjához igazítva).</summary>
    BeforeCheckIn = 0,

    /// <summary>A vendég TÁVOZÁSA után (a check-out időpontjához igazítva).</summary>
    AfterCheckOut = 1
}

/// <summary>
/// Naptár-szabály: ebből generálódik, hogy egy apartman mikor adható ki (szezon, hétvége,
/// min/max éjszaka), és ez hordozza a check-in / check-out időpontot.
///
/// Gyakorlatilag már NEM törzsadat: a Szobák űrlap mentése minden egységhez saját,
/// automatikusan létrehozott rekordot gyárt (lásd ApartmentsController.Save). A TAKARÍTÁS
/// ezért nem itt él, hanem a szálláshelyen (Property) — ott van a varázsló takarítás lépése is.
/// </summary>
public class AvailabilityRule
{
    public int Id { get; set; }

    public int WorkspaceId { get; set; }
    public Workspace? Workspace { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Egész évben kiadható; ha false, a MonthFrom–MonthTo tartomány él.</summary>
    public bool OpenAllYear { get; set; } = true;

    [Range(1, 12)]
    public int MonthFrom { get; set; } = 1;

    /// <summary>Lehet átfordulós (pl. 12 → 2 = decembertől februárig).</summary>
    [Range(1, 12)]
    public int MonthTo { get; set; } = 12;

    /// <summary>Csak hétvégére (szombat/vasárnap éjszakákra) adható ki.</summary>
    public bool WeekendsOnly { get; set; }

    [Range(1, 365)]
    public int MinNights { get; set; } = 1;

    [Range(1, 365)]
    public int MaxNights { get; set; } = 30;

    /// <summary>Ettől az időponttól foglalható el az apartman érkezéskor.</summary>
    public TimeOnly CheckInTime { get; set; } = new(14, 0);

    /// <summary>Eddig kell elhagyni az apartmant távozáskor.</summary>
    public TimeOnly CheckOutTime { get; set; } = new(10, 0);

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
