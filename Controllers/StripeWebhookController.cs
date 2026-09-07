using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace foglalas.Controllers;

/// <summary>
/// Stripe hívja meg (nincs bejelentkezés) — a hitelesítés az aláírás-ellenőrzésen
/// (Stripe-Signature fejléc) múlik, nem cookie-n. Az előfizetés-sorokat a
/// customer.subscription.* eseményekből tartjuk szinkronban (a Checkout Session
/// subscription_data.metadata-ja a létrejövő Stripe-előfizetésre is átkerül).
/// </summary>
[Route("stripe/webhook")]
public class StripeWebhookController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly StripeOptions _stripe;
    private readonly IActivityLogger _log;
    private readonly SubscriptionChangeService _changes;

    public StripeWebhookController(AppDbContext db, IOptions<StripeOptions> stripe, IActivityLogger log,
        SubscriptionChangeService changes)
    {
        _db = db;
        _stripe = stripe.Value;
        _log = log;
        _changes = changes;
    }

    [HttpPost]
    public async Task<IActionResult> Handle()
    {
        var json = await new StreamReader(Request.Body).ReadToEndAsync();

        Stripe.Event stripeEvent;
        try
        {
            // throwOnApiVersionMismatch: false — a Stripe fiók API-verziója eltérhet a Stripe.net
            // SDK-ba pinnelt verziótól; ez nem hitelesítési hiba, csak informatív különbség.
            stripeEvent = Stripe.EventUtility.ConstructEvent(json, Request.Headers["Stripe-Signature"], _stripe.WebhookSecret,
                throwOnApiVersionMismatch: false);
        }
        catch (Exception ex)
        {
            await _log.ErrorAsync("StripeWebhookController", "SignatureInvalid", "Érvénytelen Stripe webhook aláírás.", ex);
            return BadRequest();
        }

        switch (stripeEvent.Type)
        {
            case "customer.subscription.created":
            case "customer.subscription.updated":
                if (stripeEvent.Data.Object is Stripe.Subscription created)
                    await UpsertAsync(created);
                break;

            case "customer.subscription.deleted":
                if (stripeEvent.Data.Object is Stripe.Subscription deleted)
                    await CancelAsync(deleted);
                break;
        }

        return Ok();
    }

    private async Task UpsertAsync(Stripe.Subscription sub)
    {
        var row = await _db.Subscriptions.FirstOrDefaultAsync(s => s.StripeSubscriptionId == sub.Id);
        if (row is null)
        {
            if (!sub.Metadata.TryGetValue("partnerId", out var partnerIdStr) || !int.TryParse(partnerIdStr, out var partnerId))
                return;
            if (!sub.Metadata.TryGetValue("planId", out var planIdStr) || !int.TryParse(planIdStr, out var planId))
                return;
            var cycle = sub.Metadata.TryGetValue("cycle", out var cycleStr) && Enum.TryParse<BillingCycle>(cycleStr, out var c)
                ? c
                : BillingCycle.Monthly;

            // Egy Stripe-előfizetés indításakor a korábbi (pl. Alap) aktív sor lezárul.
            var previouslyActive = await _db.Subscriptions
                .Where(s => s.PartnerId == partnerId && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Paused))
                .ToListAsync();
            foreach (var p in previouslyActive)
            {
                p.Status = SubscriptionStatus.Cancelled;
                p.CancelledAtUtc = DateTime.UtcNow;
            }

            row = new Subscription
            {
                PartnerId = partnerId,
                PlanId = planId,
                Cycle = cycle,
                Provider = PaymentProvider.Stripe,
                StripeSubscriptionId = sub.Id,
                StripeCustomerId = sub.CustomerId
            };
            _db.Subscriptions.Add(row);

            await _log.InfoAsync("StripeWebhookController", "SubscriptionCreated",
                $"Stripe előfizetés létrehozva: Partner #{partnerId}, csomag #{planId}, {sub.Id}.");
        }

        var previousStripeStatus = row.StripeStatus;

        // "past_due" = sikertelen terhelés, de a Stripe még újrapróbálkozik (napokig) — ilyenkor
        // NEM zárjuk ki azonnal a partnert, türelmi időt kapnak, amíg a Stripe végleg el nem dönti
        // (utána vagy sikeres lesz és "active"-ra vált, vagy "canceled"/customer.subscription.deleted jön).
        // A pause_collection NEM változtatja a "status"-t (az "active" marad szünetelés alatt is) —
        // ezért ezt külön, elsőként ellenőrizzük, akár admin-oldalról, akár közvetlenül Stripe-on
        // állították be, a szinkron így mindig helyes marad.
        row.Status = sub.PauseCollection is not null
            ? SubscriptionStatus.Paused
            : sub.Status is "active" or "trialing" or "past_due" ? SubscriptionStatus.Active : SubscriptionStatus.Cancelled;
        row.StripeStatus = sub.Status;
        row.CancelAtPeriodEnd = sub.CancelAtPeriodEnd;

        // A csomagot és a ciklust a Stripe-on ténylegesen érvényes Price-ból olvassuk vissza, nem
        // csak a létrehozáskori metaadatból — így az időszak végén lefutó ütemezett ciklusváltás
        // (pl. éves → havi) is helyesen frissíti a helyi sort, holott azt nem mi indítottuk el.
        var matched = SubscriptionChangeService.MatchPrice(
            await _db.SubscriptionPlans.AsNoTracking().ToListAsync(),
            sub.Items?.Data?.FirstOrDefault()?.Price?.Id);
        if (matched is { } m)
        {
            row.PlanId = m.Plan.Id;
            row.Cycle = m.Cycle;
        }

        // Ha a Stripe-on már nincs ütemezés, vagy a ciklus megegyezik az ütemezettel, akkor a
        // váltás lefutott (vagy visszavonták) — a függő állapotot le kell venni a sorról.
        row.StripeScheduleId = sub.ScheduleId;
        if (string.IsNullOrEmpty(sub.ScheduleId) || row.PendingCycle == row.Cycle)
            row.PendingCycle = null;
        // Újabb Stripe API-verzióban a current_period_end tételenként (SubscriptionItem), nem az
        // előfizetésen szerepel — az első (egyetlen) tételből olvassuk.
        row.CurrentPeriodEndUtc = sub.Items?.Data?.FirstOrDefault()?.CurrentPeriodEnd;

        if (sub.Status == "past_due" && previousStripeStatus != "past_due")
            await _log.WarnAsync("StripeWebhookController", "PastDue", $"Fizetési probléma: Partner #{row.PartnerId}, {sub.Id}.");

        await _db.SaveChangesAsync();
    }

    private async Task CancelAsync(Stripe.Subscription sub)
    {
        var row = await _db.Subscriptions.FirstOrDefaultAsync(s => s.StripeSubscriptionId == sub.Id);
        if (row is null) return;

        row.Status = SubscriptionStatus.Cancelled;
        row.StripeStatus = sub.Status;
        row.CancelledAtUtc = DateTime.UtcNow;
        row.CancelAtPeriodEnd = false;
        row.PendingCycle = null;
        row.StripeScheduleId = null;
        await _db.SaveChangesAsync();

        await _log.InfoAsync("StripeWebhookController", "SubscriptionCancelled", $"Stripe előfizetés lemondva: {sub.Id}.");

        // A kifizetett időszak ezzel járt le: a partner az Alap (ingyenes) csomagon folytatja,
        // különben a SubscriptionGateMiddleware kizárná a felületről. Aki a fiókját törölte
        // (IsActive == false), annak szándékosan nem nyitunk új sort.
        var partner = await _db.Partners.AsNoTracking().FirstOrDefaultAsync(p => p.Id == row.PartnerId);
        if (partner is { IsActive: true })
            await _changes.FallBackToFreeAsync(row.PartnerId);
    }
}
