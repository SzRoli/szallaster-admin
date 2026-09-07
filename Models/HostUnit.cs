using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>
/// Vendéglátó egység — a szálláshely mögötti hivatalos (jogi/NTAK) adatok,
/// a Booking.com logikája szerint külön objektumként. Egy partner több
/// vendéglátó egységet is felvehet, és több szálláshelyhez rendelheti ugyanazt.
/// </summary>
public class HostUnit
{
    public int Id { get; set; }

    public int WorkspaceId { get; set; }
    public Workspace? Workspace { get; set; }

    /// <summary>Hivatalos (cégjegyzék / működési engedély szerinti) név.</summary>
    [Required, MaxLength(200)]
    public string OfficialName { get; set; } = string.Empty;

    [MaxLength(30)]
    public string? TaxNumber { get; set; }

    // --- NTAK ---
    [MaxLength(50)]
    public string? NtakRegNumber { get; set; }

    /// <summary>NTAK szerinti szálláshely-típus (pl. magánszálláshely, egyéb szálláshely).</summary>
    [MaxLength(100)]
    public string? NtakAccommodationType { get; set; }

    /// <summary>NTAK szerinti kategória/minősítés.</summary>
    [MaxLength(100)]
    public string? NtakCategory { get; set; }

    /// <summary>Üzemeltető neve (ha eltér a hivatalos névtől).</summary>
    [MaxLength(200)]
    public string? OperatorName { get; set; }

    // --- Kapcsolattartó ---
    [MaxLength(150)]
    public string? ContactName { get; set; }

    [MaxLength(256)]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(50)]
    public string? BankAccount { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Az NTAK-hoz szükséges törzsadatok hiánytalanul megvannak-e.</summary>
    public bool NtakReady =>
        !string.IsNullOrWhiteSpace(OfficialName)
        && !string.IsNullOrWhiteSpace(TaxNumber)
        && !string.IsNullOrWhiteSpace(NtakRegNumber)
        && !string.IsNullOrWhiteSpace(NtakAccommodationType);
}
