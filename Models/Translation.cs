using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>
/// Egy szótári bejegyzés: kulcs + nyelv → megjelenő szöveg. A publikus portál (kezdőlap,
/// szállásoldal) minden felirata innen jön, így a magyar/angol/német változat adatbázisból
/// szerkeszthető, kód-módosítás nélkül.
///
/// A kulcs pont-tagolt, "terület.elem" alakú (pl. "home.search.destination"). Hiányzó
/// fordításnál a <see cref="Services.Translator"/> a magyar szövegre, végső esetben magára
/// a kulcsra esik vissza — így egy még le nem fordított felirat sem tünteti el a tartalmat.
/// </summary>
public class Translation
{
    public int Id { get; set; }

    /// <summary>Pont-tagolt azonosító, pl. "home.filter.price". Nyelvenként egyszer szerepelhet.</summary>
    [MaxLength(200)]
    public string Key { get; set; } = string.Empty;

    /// <summary>Kétbetűs nyelvkód: "hu", "en" vagy "de" (lásd <see cref="Services.SiteLanguages"/>).</summary>
    [MaxLength(5)]
    public string Lang { get; set; } = "hu";

    [MaxLength(1000)]
    public string Value { get; set; } = string.Empty;

    /// <summary>Csoportosítás a későbbi admin-szerkesztőhöz (pl. "kezdolap", "szallasoldal").</summary>
    [MaxLength(60)]
    public string? Area { get; set; }
}
