namespace foglalas.Models;

public enum ViewKind
{
    Page = 0,
    Api = 1
}

public enum VisitorKind
{
    /// <summary>Bejelentkezett partner.</summary>
    Partner = 0,

    /// <summary>Anonim, a belépő/regisztrációs oldalra jutott — potenciális ügyfél.</summary>
    AnonymousLead = 1,

    /// <summary>Anonim, egy partner publikus foglalási oldalát nézi — vendég/foglaló.</summary>
    AnonymousGuest = 2,

    /// <summary>Anonim, egyéb (pl. kezdőlap).</summary>
    AnonymousOther = 3
}

/// <summary>
/// Egy oldalmegnyitás/API-hívás pillanatképe — a Middleware/PageViewTrackingMiddleware rögzíti
/// minden kérésnél. Ez az admin analitika (Views/Admin/Analytics.cshtml) adatforrása.
/// </summary>
public class PageView
{
    public long Id { get; set; }

    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Állandó anonim látogató-azonosító (a "vid" cookie-ból) — bejelentkezve is kitöltött,
    /// hogy a munkamenet folytonossága bejelentkezés előtt/után is követhető legyen.</summary>
    public Guid VisitorId { get; set; }

    /// <summary>Ha be van jelentkezve.</summary>
    public int? PartnerId { get; set; }

    /// <summary>Anonim vendégnél: kinek a publikus oldalát nézte.</summary>
    public int? TargetPartnerId { get; set; }

    public VisitorKind VisitorKind { get; set; }

    public ViewKind Kind { get; set; }

    public string? Controller { get; set; }

    public string? Action { get; set; }

    public string Path { get; set; } = "";

    public string Method { get; set; } = "";

    public int StatusCode { get; set; }

    public int DurationMs { get; set; }

    public string? UserAgent { get; set; }

    public string? IpAddress { get; set; }
}
