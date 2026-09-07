using Microsoft.AspNetCore.Routing;

namespace foglalas.Services;

/// <summary>
/// Útvonal-megszorítás a vanity slug útvonalakhoz (Program.cs): csak akkor illeszkedik,
/// ha a szegmens szintaktikailag érvényes slug ÉS nincs a foglalt szavak listáján. Így a
/// valódi alkalmazás-útvonalak (kontrollerek, statikus fájlok) soha nem ütköznek vele —
/// azokra ez a megszorítás egyszerűen nem illeszkedik, a routing a helyes végpontra esik.
/// </summary>
public class NotReservedSlugConstraint : IRouteConstraint
{
    public bool Match(HttpContext? httpContext, IRouter? route, string routeKey,
        RouteValueDictionary values, RouteDirection routeDirection)
    {
        if (!values.TryGetValue(routeKey, out var value) || value is not string s || s.Length == 0)
            return false;

        var normalized = Slugs.Normalize(s);
        return normalized == s.ToLowerInvariant() && Slugs.IsValid(normalized);
    }
}
