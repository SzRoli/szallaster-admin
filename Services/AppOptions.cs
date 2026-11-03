namespace foglalas.Services;

/// <summary>Az appsettings.json "App" szekciója — az élő oldal alap-URL-je, amit a
/// háttérfolyamatok (pl. email-küldés) használnak abszolút linkek összeállításához,
/// mivel ott nincs HTTP-kérés kontextus, amiből ezt ki lehetne olvasni.</summary>
public class AppOptions
{
    /// <summary>A PUBLIKUS portál címe (szallaster.hu) — ide mutatnak a vendégeknek szóló
    /// linkek a levelekben. Végén perjel nélkül.</summary>
    public string BaseUrl { get; set; } = "";

    /// <summary>ENNEK az appnak (a partner-adminnak) a saját címe, pl. "https://admin.szallaster.hu".
    /// A kereső-optimalizáláshoz kell: a canonical URL, a sitemap és az Open Graph címkék
    /// abszolút URL-t várnak, a robots.txt pedig a sitemap teljes címét. Üresen hagyva a
    /// kérésből olvassuk ki, ami fejlesztéskor helyes, élesben viszont proxy mögött nem az.</summary>
    public string AdminBaseUrl { get; set; } = "";

    /// <summary>A support postafiók címe — ide megy a hibajelentő widget üzenete.</summary>
    public string SupportEmail { get; set; } = "";

    /// <summary>Közös titok a szálláshely-varázsló élő előnézetéhez (lásd <see cref="PreviewTokens"/>):
    /// ezzel írjuk alá a még nem élesített szállás vendégoldali linkjét. A foglalas projekt
    /// App:PreviewSecret beállításával meg kell egyeznie. Üresen hagyva nincs élő előnézet.</summary>
    public string PreviewSecret { get; set; } = "";
}
