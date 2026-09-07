namespace foglalas.Services;

/// <summary>Hitelesítési séma- és igénynevek egy helyen, hogy a Program.cs és az
/// AccountController biztosan ugyanazt a szöveget használja.</summary>
public static class AuthSchemes
{
    /// <summary>Rövid életű köztes cookie, ami a külső szolgáltatótól (Google) visszakapott
    /// identitást tartja addig, amíg megkeressük vagy létrehozzuk hozzá a partner-fiókot.
    /// A partner a saját cookie-nkba csak ezután kerül be.</summary>
    public const string External = "External";

    /// <summary>A Google "email_verified" mezőjéből képzett igény neve.</summary>
    public const string EmailVerifiedClaim = "urn:google:email_verified";
}
