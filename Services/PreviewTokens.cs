using System.Security.Cryptography;
using System.Text;

namespace foglalas.Services;

/// <summary>
/// A szálláshely-varázsló élő előnézete: a még nem élesített (inaktív) szálláshely
/// szállásoldala is megnyitható egy rövid ideig érvényes, aláírt "?preview=" kulccsal.
/// A kulcs formátuma "{lejárat unix-másodpercben}.{HMAC-SHA256 base64url}", az aláírt szöveg
/// "{workspaceId}:{propertyId}:{lejárat}". Ugyanez az osztály él a foglalas (publikus)
/// projektben is (ott ellenőrizzük) — a kettőnek egyeznie kell, a közös titok az
/// App:PreviewSecret beállítás.
/// </summary>
public static class PreviewTokens
{
    public static string Create(string secret, int workspaceId, int propertyId, DateTimeOffset expiresUtc)
    {
        var exp = expiresUtc.ToUnixTimeSeconds();
        return $"{exp}.{Sign(secret, workspaceId, propertyId, exp)}";
    }

    public static bool IsValid(string? secret, string? token, int workspaceId, int propertyId)
    {
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(token)) return false;
        var dot = token.IndexOf('.');
        if (dot <= 0 || !long.TryParse(token[..dot], out var exp)) return false;
        if (DateTimeOffset.FromUnixTimeSeconds(exp) < DateTimeOffset.UtcNow) return false;
        var expected = Encoding.ASCII.GetBytes(Sign(secret, workspaceId, propertyId, exp));
        var actual = Encoding.ASCII.GetBytes(token[(dot + 1)..]);
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    private static string Sign(string secret, int workspaceId, int propertyId, long exp)
    {
        var mac = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret),
            Encoding.UTF8.GetBytes($"{workspaceId}:{propertyId}:{exp}"));
        return Convert.ToBase64String(mac).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
