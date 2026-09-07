namespace foglalas.Services;

/// <summary>Egy bejelentkezés NÉLKÜL elérhető admin oldal, amit a keresőnek is szánunk.</summary>
/// <param name="Path">A kérés útvonala, ahogy a böngészőben megjelenik (perjellel kezdve).</param>
/// <param name="NavLabel">Rövid felirat a fejléc/lábléc linkekhez.</param>
/// <param name="Title">A teljes &lt;title&gt; — ez jelenik meg a Google találati listáján.</param>
/// <param name="MetaDescription">A találat alatti leírás. 150–160 karakter körül a hasznos.</param>
/// <param name="Priority">sitemap.xml prioritás (0–1), csak egymáshoz képest értelmezendő.</param>
/// <param name="InNav">Kerüljön-e ki a lábléc menüjébe.</param>
public record PublicPage(
    string Path,
    string NavLabel,
    string Title,
    string MetaDescription,
    double Priority,
    bool InNav = true);

/// <summary>
/// A partner-admin (admin.szallaster.hu) publikus felülete — EZ AZ IGAZSÁG FORRÁSA ahhoz,
/// hogy mit indexelhet a Google. Ami nincs ebben a listában, az „noindex” fejlécet kap és
/// nem kerül be a sitemapbe sem: a bejelentkezés mögötti felület (vezérlőpult, naptár,
/// szerkesztő, beállítások) nem publikus tartalom.
///
/// Szándékos munkamegosztás a portállal (szallaster.hu), hogy ne versenyezzenek egymással
/// ugyanazokra a keresésekre:
///   • portál  → szállástípus szerinti keresések („faház kiadás”, „panzió kiadás”),
///   • admin   → a szoftverre irányuló keresések („szálláskezelő rendszer”,
///               „foglalási rendszer szállásadóknak”, „apartman kezelő program”).
/// A két oldal kölcsönösen hivatkozik egymásra, így a kereső mindkettőt bejárja.
/// </summary>
public static class PublicPages
{
    public const string Brand = "Szállástér";

    public static readonly IReadOnlyList<PublicPage> All = new List<PublicPage>
    {
        new("/", "Kezdőlap",
            "Szálláskezelő és foglalási rendszer szállásadóknak — Szállástér",
            "Foglalási rendszer, naptár, árazás és saját weboldal egy helyen, szállásadóknak. Ingyenes kezdés, havidíj nélkül, csak 3% jutalékkal a foglalások után.",
            1.0),

        new("/funkciok", "Funkciók",
            "Szálláskezelő program funkciói: naptár, árazás, weboldal — Szállástér",
            "Mit tud a Szállástér: foglalási naptár jóváhagyással, szezonális árazás, automatikus levelek, IFA kimutatás, saját foglalható weboldal és vendéglink.",
            0.9),

        new("/arak", "Árak",
            "Árak és csomagok — szálláskezelő rendszer havidíj nélkül is",
            "Az Alap csomag ingyenes és korlátlan ideig használható, 3% jutalékkal. A Prémium alacsonyabb jutalékot ad havidíjért. Belépési díj és hűségidő nincs.",
            0.9),

        new("/Account/Register", "Regisztráció",
            "Ingyenes partner regisztráció — Szállástér szálláskezelő",
            "Hozd létre a partner-fiókod pár perc alatt, vidd fel a szállásod, és oszd meg az első foglalási linked. Bankkártya nem kell hozzá.",
            0.8),

        new("/Home/Privacy", "Adatvédelem",
            "Adatvédelmi tájékoztató — Szállástér",
            "Hogyan kezeljük a partnerek és a vendégek adatait a Szállástér szálláskezelő rendszerben.",
            0.3,
            InNav: false),
    };

    /// <summary>A portál (szallaster.hu) beszálló oldalai — kereszthivatkozásnak a láblécbe.
    /// A lista szándékos másolat: a két projekt külön fut, nincs közös kódjuk. Ha ott új
    /// oldal születik, ide is fel kell venni (a hiányzó link csak elmaradt linkerő, nem hiba).</summary>
    public static readonly IReadOnlyList<(string Slug, string Label)> PortalLandingPages = new List<(string, string)>
    {
        ("fahaz-kiadas", "Faház kiadás"),
        ("panzio-kiadas", "Panzió kiadás"),
        ("apartman-kiadas", "Apartman kiadás"),
        ("vendeghaz-kiadas", "Vendégház kiadás"),
        ("nyaralo-kiadas", "Nyaraló kiadás"),
        ("szalloda-foglalasi-rendszer", "Szálloda foglalási rendszer"),
    };

    public static IEnumerable<PublicPage> Nav => All.Where(p => p.InNav);

    /// <summary>Megkeresi az útvonalhoz tartozó publikus oldalt, vagy null-t ad, ha az
    /// útvonal nem publikus (tehát nem indexelhető).</summary>
    public static PublicPage? Find(string? path)
    {
        var normalized = Normalize(path);
        return All.FirstOrDefault(p => Normalize(p.Path) == normalized);
    }

    /// <summary>Kisbetűsít és levágja a záró perjelet, hogy a "/Funkciok/" és a "/funkciok"
    /// ugyanaz az oldal legyen — különben ugyanaz a tartalom több URL-en indexelődne.</summary>
    private static string Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "/";
        var trimmed = path.Trim().TrimEnd('/');
        return trimmed.Length == 0 ? "/" : trimmed.ToLowerInvariant();
    }
}
