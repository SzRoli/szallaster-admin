using System.Text.RegularExpressions;

namespace foglalas.Services;

/// <summary>
/// Egyedi URL-azonosítók (vanity slug) normalizálása és a foglalt szavak listája —
/// ez utóbbi biztosítja, hogy egy partner/szállás azonosítója soha ne fedje el a
/// valódi alkalmazás-útvonalakat (pl. senki ne állíthasson be "dashboard" azonosítót).
/// </summary>
public static partial class Slugs
{
    public static string Normalize(string? input)
    {
        var s = (input ?? "").Trim().ToLowerInvariant();
        s = s.Replace('á', 'a').Replace('é', 'e').Replace('í', 'i')
             .Replace('ó', 'o').Replace('ö', 'o').Replace('ő', 'o')
             .Replace('ú', 'u').Replace('ü', 'u').Replace('ű', 'u');
        s = NonAlphaNumRegex().Replace(s, "-").Trim('-');
        return s;
    }

    public static bool IsValid(string slug) =>
        slug.Length is >= 2 and <= 60 && !Reserved.Contains(slug);

    /// <summary>Foglalt első-szegmensek — a vanity-útvonalak (Program.cs) ezekre soha nem illeszkednek,
    /// így a valódi alkalmazás-útvonalak (kontrollerek, statikus fájlok) elsőbbséget élveznek.</summary>
    public static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "s", "account", "admin", "apartments", "properties", "calendar", "dashboard",
        "editor", "hostunits", "home", "rules", "settings", "reports", "booking",
        "workspaces", "subscription", "stripe", "statistics", "css", "js", "lib", "images", "uploads",
        "favicon.ico", "robots.txt", "api", "error"
    };

    [GeneratedRegex(@"[^a-z0-9]+")]
    private static partial Regex NonAlphaNumRegex();

    /// <summary>
    /// A partner szállás-listájának publikus URL-je: ha van saját vendéglink-azonosítója
    /// (partnerSlug), a szép domain/{slug} címet adja, egyébként a numerikus /s/{id}/szallasok-ot.
    /// </summary>
    public static string BookingUrl(int partnerId, string? partnerSlug) =>
        string.IsNullOrEmpty(partnerSlug) ? $"/s/{partnerId}/szallasok" : $"/{partnerSlug}";

    /// <summary>
    /// Egy partner-oldal (Page) publikus URL-je: domain/{partnerSlug}/{pageSlug}, ha van
    /// vendéglink-azonosító, egyébként a numerikus /s/{partnerId}/{pageSlug}.
    /// </summary>
    public static string PageUrl(int partnerId, string? partnerSlug, string pageSlug) =>
        string.IsNullOrEmpty(partnerSlug) ? $"/s/{partnerId}/{pageSlug}" : $"/{partnerSlug}/{pageSlug}";
}
