namespace foglalas.Services;

/// <summary>
/// A lemondási/törlési űrlapokon felajánlott indokok. Egy helyen, mert a nézet ebből
/// rajzolja a rádiógombokat, a controller pedig ebből ellenőrzi a beküldött értéket —
/// így nem lehet tetszőleges szöveget beküldeni az "Egyéb" megjegyzésen kívül.
/// </summary>
public static class CancellationReasons
{
    public const string Other = "Egyéb";

    /// <summary>Miért mondja le az előfizetését.</summary>
    public static readonly string[] Subscription =
    {
        "Túl drágának találtam a szolgáltatást",
        "Kevesebb foglalásom lett, mint amire számítottam",
        "Egy másik foglalási rendszerre váltok",
        "Csak szezonálisan üzemelek, később visszatérek",
        "Hiányzik egy funkció, amire szükségem lenne",
        Other
    };

    /// <summary>Miért törli a teljes fiókját.</summary>
    public static readonly string[] Account =
    {
        "A felhasználói felület nem elégítette ki az elvárásaimat",
        "Túl drágának találtam a szolgáltatást",
        "Nem üzemeltetek tovább szálláshelyet",
        "Egy másik foglalási rendszerre váltok",
        "Nem kaptam elég segítséget a használathoz",
        Other
    };

    /// <summary>A beküldött indokot ellenőrzött szöveggé alakítja (ismeretlen érték esetén null).</summary>
    public static string? Normalize(string[] allowed, string? reason, string? comment)
    {
        if (string.IsNullOrWhiteSpace(reason) || !allowed.Contains(reason)) return null;
        var note = comment?.Trim();
        if (string.IsNullOrWhiteSpace(note)) return reason;
        return $"{reason} — {note}";
    }
}
