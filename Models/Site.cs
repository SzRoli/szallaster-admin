namespace foglalas.Models;

/// <summary>
/// A partner egyetlen, közös design-beállítása (téma, márka, fejléc-menü, lábléc) —
/// lásd SiteContent. Minden Page (aloldal) ezt örökli, ezért partnerenként csak egy sor
/// létezik belőle.
/// </summary>
public class Site
{
    public int Id { get; set; }

    public int WorkspaceId { get; set; }
    public Workspace? Workspace { get; set; }

    /// <summary>A SiteContent JSON-ként. nvarchar(max) — a szerkesztő ezt írja, a publikus render ezt olvassa.</summary>
    public string JsonModel { get; set; } = "{}";

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
