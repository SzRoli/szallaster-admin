using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>
/// Egy partner egy szerkesztett oldala. Az oldal tartalma strukturált JSON-modellként
/// tárolódik (JsonModel) — ez az "igazság forrása", ebből szerkeszt a builder és ebből
/// renderel a szerver. Így könnyen szerkeszthető, biztonságos és verziózható.
/// </summary>
public class Page
{
    public int Id { get; set; }

    public int WorkspaceId { get; set; }
    public Workspace? Workspace { get; set; }

    /// <summary>URL-barát azonosító a partneren belül (pl. "kezdolap", "rolunk").</summary>
    [Required]
    [MaxLength(120)]
    public string Slug { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// A teljes oldalmodell JSON-ként (theme, brand, menu, sections, footer...).
    /// nvarchar(max) — a szerkesztő ezt írja, a publikus render ezt olvassa.
    /// </summary>
    public string JsonModel { get; set; } = "{}";

    public bool IsPublished { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
