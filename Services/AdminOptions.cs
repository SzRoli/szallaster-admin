namespace foglalas.Services;

/// <summary>
/// Admin beállítások az appsettings.json „Admin” szekciójából.
/// Az itt felsorolt email címekhez tartozó partner kap „Admin” szerepet.
/// </summary>
public class AdminOptions
{
    public List<string> Emails { get; set; } = new();

    public bool IsAdmin(string? email) =>
        !string.IsNullOrWhiteSpace(email) &&
        Emails.Any(e => string.Equals(e.Trim(), email.Trim(), StringComparison.OrdinalIgnoreCase));
}
