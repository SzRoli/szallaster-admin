namespace foglalas.Services.Ai;

/// <summary>
/// Az appsettings.json "OpenAI" szekciója — az AI súgó beállításai. Üres kulcs esetén a
/// súgó nem jelenik meg a felületen (a végpont pedig beszédes hibát ad vissza).
/// </summary>
public class AiOptions
{
    public string ApiKey { get; set; } = "";

    /// <summary>A használt modell azonosítója (pl. gpt-4o-mini).</summary>
    public string Model { get; set; } = "gpt-4o-mini";

    /// <summary>Partnerenként naponta beküldhető kérdések száma — a spam ellen.</summary>
    public int DailyMessageLimit { get; set; } = 50;

    /// <summary>Egy válaszon belül legfeljebb ennyi adatbázis-lekérdezést futtathat a modell.</summary>
    public int MaxToolCalls { get; set; } = 6;

    /// <summary>Ennyi korábbi üzenetet küldünk vissza a modellnek a beszélgetésből.</summary>
    public int HistoryMessageLimit { get; set; } = 20;

    /// <summary>Partnerenként naponta ennyi AI-os email-sablon generálás engedélyezett.</summary>
    public int EmailDailyLimit { get; set; } = 10;

    public bool Enabled => !string.IsNullOrWhiteSpace(ApiKey);
}
