namespace foglalas.Services;

public class GoogleOptions
{
    /// <summary>Google Maps JavaScript API kulcs — a szálláshely-varázsló "Cím" lépésének
    /// címkiegészítéséhez és térképéhez (Places + Geocoding). A kulcs a böngészőbe kerül
    /// (ez a Maps JS API-nál elkerülhetetlen), ezért a Google Cloud Console-ban HTTP-referrer
    /// megkötést KELL rá tenni (admin.szallaster.hu/*, localhost:*), különben más oldalról is
    /// használható a mi kvótánkon. Üres kulcsnál a címkereső és a térkép egyszerűen nem jelenik
    /// meg — a címet ilyenkor kézzel lehet kitölteni.</summary>
    public string MapsApiKey { get; set; } = "";

    /// <summary>Google Analytics 4 mérési azonosító (G-XXXXXXXXXX). Üresen hagyva a gtag
    /// szkript egyáltalán nem kerül ki az oldalra — fejlesztés közben így nem szennyezi az
    /// éles mérést. Csak a bejelentkezés előtti (marketing) oldalakon töltjük be, mert a
    /// belépés utáni felhasználást a beépített Analitika oldal méri.</summary>
    public string AnalyticsId { get; set; } = "";

    /// <summary>A Google Search Console HTML-címkés tulajdon-hitelesítésének kódja: a
    /// &lt;meta name="google-site-verification" content="..."&gt; content értéke. Üresen a
    /// meta nem kerül ki. DNS-alapú hitelesítésnél nem kell kitölteni.</summary>
    public string SearchConsoleVerification { get; set; } = "";

    /// <summary>OAuth 2.0 kliens-azonosító a Google Cloud Console-ból ("Bejelentkezés
    /// Google-fiókkal"). Üresen hagyva a Google-belépés teljesen kikapcsol: a séma be sem
    /// regisztrálódik, és a gomb sem jelenik meg a belépés/regisztráció oldalon.</summary>
    public string ClientId { get; set; } = "";

    /// <summary>Az OAuth-kliens titka. TITOK — élesben környezeti változóban vagy
    /// felhasználói titokként (dotnet user-secrets) tartsd, ne a repóban.</summary>
    public string ClientSecret { get; set; } = "";

    /// <summary>Igaz, ha a Google-belépéshez minden szükséges adat megvan.</summary>
    public bool GoogleLoginEnabled =>
        !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);
}
