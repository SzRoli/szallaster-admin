using foglalas.Data;
using foglalas.Services;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Middleware;

/// <summary>
/// Ha egy bejelentkezett Partner próbaideje lejárt és nincs aktív előfizetése, minden
/// admin-oldal helyett a csomagválasztóra (/Subscription) irányítja — onnan nem lehet
/// tovább navigálni, amíg nem választ csomagot. Admin szerepű felhasználóra (üzemeltető)
/// és az Account/Subscription kontrollerekre nem vonatkozik (különben redirect-hurok lenne).
/// </summary>
public class SubscriptionGateMiddleware
{
    private static readonly HashSet<string> ExemptControllers = new(StringComparer.OrdinalIgnoreCase)
    {
        "Account", "Subscription"
    };

    private readonly RequestDelegate _next;

    public SubscriptionGateMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, AppDbContext db, SubscriptionService subscriptions)
    {
        if (context.User.Identity?.IsAuthenticated != true || context.User.IsInRole("Admin"))
        {
            await _next(context);
            return;
        }

        // Csak valódi MVC-akciókra vonatkozik (statikus fájlokra/egyéb végpontokra nem).
        var controllerName = context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>()?.ControllerName;
        if (controllerName is null || ExemptControllers.Contains(controllerName))
        {
            await _next(context);
            return;
        }

        var partnerId = context.User.GetPartnerId();
        if (partnerId is null)
        {
            await _next(context);
            return;
        }

        var partner = await db.Partners.AsNoTracking().FirstOrDefaultAsync(p => p.Id == partnerId.Value);
        if (partner is null)
        {
            await _next(context);
            return;
        }

        if (await subscriptions.RequiresPlanSelectionAsync(partner))
        {
            context.Response.Redirect("/Subscription");
            return;
        }

        await _next(context);
    }
}
