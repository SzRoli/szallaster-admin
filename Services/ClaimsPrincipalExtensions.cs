using System.Security.Claims;

namespace foglalas.Services;

public static class ClaimsPrincipalExtensions
{
    /// <summary>A bejelentkezett partner Id-ja, vagy null ha nincs bejelentkezve.</summary>
    public static int? GetPartnerId(this ClaimsPrincipal user)
    {
        var idStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idStr, out var id) ? id : null;
    }
}
