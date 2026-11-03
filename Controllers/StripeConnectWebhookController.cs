using foglalas.Data;
using foglalas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace foglalas.Controllers;

/// <summary>
/// A partnerek összekötött Stripe-fiókjainak webhookja (a Dashboardon „Connected accounts”
/// típusú végpontként, account.updated eseményre). Így a fiók állapota (fogadhat-e már
/// kártyás fizetést) akkor is frissül, ha a partner a regisztrációt később fejezi be.
/// </summary>
[Route("stripe/connect-webhook")]
public class StripeConnectWebhookController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly StripeOptions _stripe;
    private readonly IActivityLogger _log;

    public StripeConnectWebhookController(AppDbContext db, IOptions<StripeOptions> stripe, IActivityLogger log)
    {
        _db = db;
        _stripe = stripe.Value;
        _log = log;
    }

    [HttpPost]
    public async Task<IActionResult> Handle()
    {
        var json = await new StreamReader(Request.Body).ReadToEndAsync();

        Stripe.Event stripeEvent;
        try
        {
            stripeEvent = Stripe.EventUtility.ConstructEvent(json, Request.Headers["Stripe-Signature"], _stripe.ConnectWebhookSecret,
                throwOnApiVersionMismatch: false);
        }
        catch (Exception ex)
        {
            await _log.ErrorAsync("StripeConnectWebhookController", "SignatureInvalid", "Érvénytelen Stripe Connect webhook aláírás.", ex);
            return BadRequest();
        }

        if (stripeEvent.Type == "account.updated" && stripeEvent.Data.Object is Stripe.Account account)
        {
            var workspace = await _db.Workspaces.FirstOrDefaultAsync(w => w.StripeAccountId == account.Id);
            if (workspace is not null)
            {
                var wasEnabled = workspace.StripeChargesEnabled;
                StripeConnectService.Apply(workspace, account);
                await _db.SaveChangesAsync();
                if (wasEnabled != workspace.StripeChargesEnabled)
                    await _log.InfoAsync("StripeConnectWebhookController", "AccountUpdated",
                        $"Stripe-fiók ({account.Id}) kártyás fizetés: {(workspace.StripeChargesEnabled ? "aktív" : "inaktív")} — munkaterület #{workspace.Id}.");
            }
        }

        return Ok();
    }
}
