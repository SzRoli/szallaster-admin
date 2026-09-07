using System.Diagnostics;
using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Middleware;

/// <summary>
/// Minden oldalmegnyitást/API-hívást rögzít a PageViews táblába — ez az admin analitika
/// (Views/Admin/Analytics.cshtml) és a "ki néz most" adatforrása.
///
/// FONTOS ELHELYEZÉS: ExceptionLoggingMiddleware UTÁN, de UseOutputCache() ELŐTT fut
/// (Program.cs) — a SiteController.Page 60s output-cache-találatai megkerülnék a náluk
/// később regisztrált middleware-eket, tehát ha ez UseOutputCache() UTÁN lenne, a gyakran
/// látogatott publikus oldalak nagy részét sosem látnánk. Mivel ezen a ponton
/// UseAuthentication() még nem futott le, a bejelentkezett partner azonosításához saját
/// maga hívja meg AuthenticateAsync-et (ez csak a cookie-t dekódolja, nem ütközik a
/// később úgyis lefutó UseAuthentication()-nel).
/// </summary>
public class PageViewTrackingMiddleware
{
    private const string VisitorCookieName = "vid";

    // A webhookot és a saját analitika-poll végpontjait kihagyjuk (ne szennyezzék az adatot).
    private static readonly HashSet<string> ExemptControllers = new(StringComparer.OrdinalIgnoreCase)
    {
        "StripeWebhook"
    };

    private static readonly HashSet<string> ExemptAdminPollActions = new(StringComparer.OrdinalIgnoreCase)
    {
        "LogsData", "AnalyticsLive", "AnalyticsHeatmap", "AnalyticsHeatmapCell"
    };

    // Az iCal export (/ical/{token}.ics) gépi lekérés: a Booking.com és a Szállás.hu
    // szervere kéri le rendszeresen. Nem oldalmegtekintés, nem való az analitikába.
    private static readonly HashSet<string> ExemptActions = new(StringComparer.OrdinalIgnoreCase)
    {
        "Ical.Export"
    };

    private readonly RequestDelegate _next;

    public PageViewTrackingMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, AppDbContext db, IActivityLogger log)
    {
        var descriptor = context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
        if (descriptor is null || ExemptControllers.Contains(descriptor.ControllerName)
            || ExemptActions.Contains($"{descriptor.ControllerName}.{descriptor.ActionName}")
            || (descriptor.ControllerName == "Admin" && ExemptAdminPollActions.Contains(descriptor.ActionName)))
        {
            await _next(context);
            return;
        }

        var visitorId = GetOrSetVisitorId(context);

        var authResult = await context.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        int? partnerId = null;
        int? targetPartnerId = null;
        VisitorKind visitorKind;

        if (authResult.Succeeded && authResult.Principal?.GetPartnerId() is { } pid)
        {
            partnerId = pid;
            visitorKind = VisitorKind.Partner;
        }
        else if (descriptor.ControllerName == "Account" && descriptor.ActionName is "Login" or "Register")
        {
            visitorKind = VisitorKind.AnonymousLead;
        }
        else if (descriptor.ControllerName is "Booking" or "Site")
        {
            visitorKind = VisitorKind.AnonymousGuest;
            targetPartnerId = await ResolveTargetPartnerIdAsync(context, db);
        }
        else
        {
            visitorKind = VisitorKind.AnonymousOther;
        }

        var sw = Stopwatch.StartNew();
        await _next(context);
        sw.Stop();

        try
        {
            var contentType = context.Response.ContentType;
            var kind = contentType is not null && contentType.Contains("application/json", StringComparison.OrdinalIgnoreCase)
                ? ViewKind.Api
                : ViewKind.Page;

            var userAgent = context.Request.Headers.UserAgent.ToString();

            db.PageViews.Add(new PageView
            {
                VisitorId = visitorId,
                PartnerId = partnerId,
                TargetPartnerId = targetPartnerId,
                VisitorKind = visitorKind,
                Kind = kind,
                Controller = descriptor.ControllerName,
                Action = descriptor.ActionName,
                Path = context.Request.Path.Value ?? "",
                Method = context.Request.Method,
                StatusCode = context.Response.StatusCode,
                DurationMs = (int)sw.ElapsedMilliseconds,
                UserAgent = string.IsNullOrEmpty(userAgent) ? null : (userAgent.Length > 300 ? userAgent[..300] : userAgent),
                IpAddress = context.Connection.RemoteIpAddress?.ToString()
            });
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // A követés hibája soha ne törje meg a valódi kérést.
            await log.ErrorAsync("PageViewTrackingMiddleware", "SaveFailed", "PageView mentése sikertelen.", ex);
        }
    }

    private static Guid GetOrSetVisitorId(HttpContext context)
    {
        if (Guid.TryParse(context.Request.Cookies[VisitorCookieName], out var existing))
            return existing;

        var id = Guid.NewGuid();
        context.Response.Cookies.Append(VisitorCookieName, id.ToString(), new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddYears(2)
        });
        return id;
    }

    /// <summary>Anonim vendégnél: a route "partnerId" (valójában WorkspaceId — lásd BookingController/
    /// SiteController) vagy "partnerSlug" (Workspace.Slug) alapján feloldja a Workspace tulajdonos
    /// Partner.Id-ját.</summary>
    private static async Task<int?> ResolveTargetPartnerIdAsync(HttpContext context, AppDbContext db)
    {
        var route = context.Request.RouteValues;

        if (route.TryGetValue("partnerId", out var pidObj) && int.TryParse(pidObj?.ToString(), out var workspaceId))
        {
            return await db.Workspaces.AsNoTracking()
                .Where(w => w.Id == workspaceId)
                .Select(w => (int?)w.PartnerId)
                .FirstOrDefaultAsync();
        }

        if (route.TryGetValue("partnerSlug", out var slugObj) && slugObj is string { Length: > 0 } slug)
        {
            return await db.Workspaces.AsNoTracking()
                .Where(w => w.Slug == slug.ToLowerInvariant())
                .Select(w => (int?)w.PartnerId)
                .FirstOrDefaultAsync();
        }

        return null;
    }
}
