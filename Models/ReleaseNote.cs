namespace foglalas.Models;

public enum ChangeKind
{
    Added,    // Új funkció
    Changed,  // Módosítás
    Fixed,    // Hibajavítás
    Security  // Biztonság
}

public record ChangeItem(ChangeKind Kind, string Text);

/// <summary>
/// Egy kiadás (verzió) a changelogban: mikor, milyen verzió, milyen változásokkal.
/// A lista forrása: <see cref="foglalas.Services.ChangeLog"/>.
/// </summary>
public record ReleaseNote(string Version, DateOnly Date, string Title, IReadOnlyList<ChangeItem> Changes);
