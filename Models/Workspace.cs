using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>
/// Egy önálló "üzlet" / munkaterület egy partner (login) alatt. Egy Partner több
/// Workspace-t is birtokolhat, ugyanazzal a bejelentkezéssel válthat közöttük — minden
/// üzleti adat (szállások, foglalások, oldalak/design, árazás stb.) Workspace-enként
/// teljesen elkülönül.
/// </summary>
public class Workspace
{
    public int Id { get; set; }

    /// <summary>A tulajdonos login-fiók.</summary>
    public int PartnerId { get; set; }
    public Partner? Partner { get; set; }

    /// <summary>A váltóban és a kezelő listában megjelenő név.</summary>
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = "Saját munkaterület";

    /// <summary>
    /// Egyedi, saját maga választotta URL-azonosító (pl. "x-jakab") — ha ki van töltve,
    /// a publikus szállás-választó a domain/{Slug} címen is elérhető a /s/{Id}/szallasok
    /// mellett. Egyedi az összes munkaterület között; bármikor átírható.
    /// </summary>
    [MaxLength(60)]
    public string? Slug { get; set; }

    /// <summary>Az értékelési felület ki/be kapcsolása ennek a munkaterületnek a publikus oldalán.</summary>
    public bool ReviewsEnabled { get; set; } = true;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<Page> Pages { get; set; } = new List<Page>();
}
