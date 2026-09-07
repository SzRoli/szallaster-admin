using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>
/// Értékelési szempont, amit a partner rögzít (pl. "Személyzet", "Felszereltség").
/// A vendégek ezek mentén pontoznak 1–10-ig.
/// </summary>
public class ReviewCriterion
{
    public int Id { get; set; }

    public int WorkspaceId { get; set; }
    public Workspace? Workspace { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>Egy vendég-értékelés: pontszámok szempontonként + szöveges komment.</summary>
public class Review
{
    public int Id { get; set; }

    public int WorkspaceId { get; set; }
    public Workspace? Workspace { get; set; }

    /// <summary>Az értékelt szálláshely. Önálló, szálláshelyhez nem rendelt egységnél üres.</summary>
    public int? PropertyId { get; set; }
    public Property? Property { get; set; }

    /// <summary>Csak önálló, szálláshelyhez nem rendelt egység értékelésekor van kitöltve.</summary>
    public int? ApartmentId { get; set; }
    public Apartment? Apartment { get; set; }

    /// <summary>
    /// A foglalás, amire az értékelés épül — csak jóváhagyott, le nem mondott, már
    /// lezárult tartózkodásra hozható létre, az email-linkben kapott token azonosítja.
    /// Egy foglaláshoz legfeljebb egy értékelés tartozhat.
    /// </summary>
    public int? BookingId { get; set; }
    public Booking? Booking { get; set; }

    [Required]
    [MaxLength(150)]
    public string GuestName { get; set; } = string.Empty;

    [MaxLength(3000)]
    public string? Comment { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<ReviewScore> Scores { get; set; } = new List<ReviewScore>();
}

/// <summary>Egy szempont pontszáma (1–10) egy értékelésen belül.</summary>
public class ReviewScore
{
    public int Id { get; set; }

    public int ReviewId { get; set; }
    public Review? Review { get; set; }

    public int CriterionId { get; set; }
    public ReviewCriterion? Criterion { get; set; }

    [Range(1, 10)]
    public int Score { get; set; }
}
