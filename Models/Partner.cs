using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>
/// Egy regisztrált partner (szállásadó). Csak az léphet be, aki itt szerepel.
/// A jelszót soha nem tároljuk nyílt szövegként, csak hash-elve (PasswordHash).
/// </summary>
public class Partner
{
    public int Id { get; set; }

    [Required]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    /// <summary>PBKDF2 hash a Microsoft PasswordHasher-től. Nem visszafejthető.
    /// ÜRES, ha a fiók Google-belépéssel jött létre és soha nem állítottak be hozzá jelszót —
    /// ilyenkor a jelszavas belépés eleve nem is próbálkozik (lásd AccountController.Login).</summary>
    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>A Google-fiók állandó azonosítója (az OpenID "sub" igény). Akkor töltjük ki,
    /// amikor a partner először lép be Google-fiókkal. Azért ezt tároljuk az email helyett,
    /// mert az email címét bárki megváltoztathatja a Google-fióknál, a "sub" viszont soha
    /// nem változik. Null = ez a fiók nincs Google-fiókhoz kötve.</summary>
    [MaxLength(64)]
    public string? GoogleSubject { get; set; }

    [MaxLength(200)]
    public string? DisplayName { get; set; }

    /// <summary>Hamis, ha a partner a "Fiók törlése" gombbal deaktiválta magát, vagy az admin
    /// tiltotta le. Ilyenkor a belépés meg van tagadva, de az adatok (foglalások, szállások,
    /// jutalék-történet) megmaradnak — a végleges törlés admin döntése.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Mikor deaktiválta magát a partner. Null, ha soha.</summary>
    public DateTime? DeactivatedAtUtc { get; set; }

    /// <summary>A fióktörléskor választott indok (a support-levélbe is bekerül).</summary>
    [MaxLength(1000)]
    public string? DeactivationReason { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? LastLoginAtUtc { get; set; }

    /// <summary>
    /// A login alatt tartott munkaterületek — mindegyik önálló "üzlet" (szállások,
    /// foglalások, oldalak/design stb. külön-külön), a partner ugyanazzal a bejelentkezéssel
    /// vált közöttük. Lásd Workspace.
    /// </summary>
    public ICollection<Workspace> Workspaces { get; set; } = new List<Workspace>();
}
