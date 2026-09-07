using System.Text.RegularExpressions;

namespace foglalas.Services.Ai;

/// <summary>
/// A modell által írt SQL ellenőrzése futtatás ELŐTT. Az AI súgó kizárólag olvasni tud, és
/// csak a saját nézetein keresztül (lásd AiDataSchema) — ez az osztály tartja be ezt:
/// egyetlen SELECT, tiltott kulcsszavak nélkül, kizárólag engedélyezett nevekre hivatkozva.
/// A futtatás emellett visszagörgetett tranzakcióban történik (lásd AiQueryRunner), tehát
/// egy esetleges rés is hatástalan maradna.
/// </summary>
public static class AiSqlGuard
{
    private const int MaxLength = 4000;

    // Bármelyik előfordulása azonnali elutasítás. Szóhatárra illesztünk, hogy a mezőnevek
    // (pl. "UpdatedAtUtc") ne bukjanak el rajta.
    private static readonly Regex Forbidden = new(
        @"\b(insert|update|delete|merge|drop|alter|create|truncate|exec|execute|grant|revoke|deny|backup|restore|dbcc|shutdown|reconfigure|waitfor|openrowset|openquery|opendatasource|openjson|bulk|into|sys|information_schema|xp_\w+|sp_\w+|fn_\w+)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // FROM / JOIN / APPLY után álló név — csak nézet vagy nyitó zárójel (alkérdés) állhat.
    private static readonly Regex Sources = new(
        @"\b(from|join|apply)\s+(\[?[A-Za-z_][A-Za-z0-9_$#@.\]]*)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Ellenőrzi és normalizálja a modell lekérdezését. Hiba esetén false, és az <paramref name="error"/>
    /// a modellnek visszaadható (magyar) magyarázat — abból ő maga javítja a lekérdezést.
    /// </summary>
    public static bool TryValidate(string? sql, out string normalized, out string error)
    {
        normalized = "";
        error = "";

        if (string.IsNullOrWhiteSpace(sql))
        {
            error = "Üres lekérdezés.";
            return false;
        }

        var text = sql.Trim().TrimEnd(';').Trim();

        if (text.Length > MaxLength)
        {
            error = $"A lekérdezés túl hosszú (max. {MaxLength} karakter).";
            return false;
        }

        // Több utasítás vagy megjegyzés: mindkettő klasszikus kijátszási út, ezért tiltjuk.
        if (text.Contains(';'))
        {
            error = "Egyszerre csak egyetlen SELECT futtatható, pontosvessző nem használható.";
            return false;
        }
        if (text.Contains("--") || text.Contains("/*"))
        {
            error = "A lekérdezés nem tartalmazhat megjegyzést (-- vagy /* */).";
            return false;
        }

        if (!text.StartsWith("select", StringComparison.OrdinalIgnoreCase))
        {
            error = "A lekérdezésnek SELECT-tel kell kezdődnie (a WITH/CTE nem engedélyezett).";
            return false;
        }

        var forbidden = Forbidden.Match(text);
        if (forbidden.Success)
        {
            error = $"Tiltott kulcsszó a lekérdezésben: '{forbidden.Value}'. Csak adatolvasás (SELECT) lehetséges.";
            return false;
        }

        foreach (Match m in Sources.Matches(text))
        {
            var name = m.Groups[2].Value.Trim('[', ']');
            if (!AiDataSchema.AllowedViews.Contains(name))
            {
                error = $"Ismeretlen adatforrás: '{name}'. Csak ezek használhatók: "
                        + string.Join(", ", AiDataSchema.AllowedViews.Order());
                return false;
            }
        }

        normalized = text;
        return true;
    }
}
