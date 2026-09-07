namespace foglalas.Models;

public enum LogLevelKind
{
    Info = 0,
    Warning = 1,
    Error = 2
}

/// <summary>
/// Debug/aktivitás napló. Ide kerül minden művelet (létrehozás, update, oldal-megnyitás)
/// és minden hiba: melyik partner, mikor, melyik forrásból (controller/action vagy oldal),
/// és a részletes hibaüzenet (stack trace).
/// </summary>
public class LogEntry
{
    public long Id { get; set; }

    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

    public LogLevelKind Level { get; set; } = LogLevelKind.Info;

    /// <summary>Melyik bejelentkezett partnerhez köthető (ha van).</summary>
    public int? PartnerId { get; set; }

    /// <summary>Honnan származik: pl. "PageController.Save" vagy "PublicRender".</summary>
    public string? Source { get; set; }

    /// <summary>Rövid művelet-megnevezés: "Create", "Update", "Open", "Login"...</summary>
    public string? Action { get; set; }

    /// <summary>Rövid, olvasható üzenet.</summary>
    public string? Message { get; set; }

    /// <summary>Részletes hiba / stack trace (nvarchar max).</summary>
    public string? Detail { get; set; }

    public string? RequestPath { get; set; }
    public string? RequestMethod { get; set; }
    public string? IpAddress { get; set; }
}
