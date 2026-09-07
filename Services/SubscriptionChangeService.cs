using foglalas.Data;
using foglalas.Models;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Services;

/// <summary>
/// Az előfizetés-váltások egyetlen belépési pontja. MINDEN Stripe-hívás itt történik, és
/// ugyanez a metódus írja a helyi Subscription sort is — így a két oldal nem csúszhat szét.
/// A webhook (StripeWebhookController) utólag ugyanezt az állapotot még egyszer beírja a
/// Stripe visszaigazolása alapján; a kettő szándékosan ugyanarra az eredményre fut ki.
///
/// A két irány szándékosan különbözik:
///  - FELFELÉ (havi → féléves/éves): azonnal, időarányos elszámolással. A Stripe a régi ciklus
///    fel nem használt részét jóváírja, és csak a különbözetet terheli.
///  - LEFELÉ (éves → havi): a jelenlegi időszak VÉGÉN, mert azt a partner már kifizette.
///    Ezt a Stripe Subscription Schedule modellezi.
/// </summary>
public class SubscriptionChangeService
{
    private readonly AppDbContext _db;
    private readonly IActivityLogger _log;

    public SubscriptionChangeService(AppDbContext db, IActivityLogger log)
    {
        _db = db;
        _log = log;
    }

    /// <summary>A csomag adott ciklushoz tartozó Stripe Price azonosítója.</summary>
    public static string? PriceIdFor(SubscriptionPlan plan, BillingCycle cycle) => cycle switch
    {
        BillingCycle.Monthly => plan.StripePriceIdMonthly,
        BillingCycle.HalfYear => plan.StripePriceIdHalfYear,
        BillingCycle.Yearly => plan.StripePriceIdYearly,
        _ => null
    };

    /// <summary>Felfelé váltás = hosszabb (előre kifizetett) ciklus.</summary>
    public static bool IsUpgrade(BillingCycle from, BillingCycle to) =>
        PlanPricing.MonthsCovered(to) > PlanPricing.MonthsCovered(from);

    /// <summary>Melyik csomag+ciklus tartozik egy Stripe Price azonosítóhoz. A webhook ebből
    /// ismeri fel, ha a ciklus a Stripe oldalán változott meg (ütemezett váltás lefutása).</summary>
    public static (SubscriptionPlan Plan, BillingCycle Cycle)? MatchPrice(IEnumerable<SubscriptionPlan> plans, string? priceId)
    {
        if (string.IsNullOrEmpty(priceId)) return null;
        foreach (var plan in plans)
            foreach (var cycle in new[] { BillingCycle.Monthly, BillingCycle.HalfYear, BillingCycle.Yearly })
                if (PriceIdFor(plan, cycle) == priceId)
                    return (plan, cycle);
        return null;
    }

    // ---------- Ciklusváltás ----------

    public async Task ChangeCycleAsync(Subscription row, SubscriptionPlan plan, BillingCycle newCycle)
    {
        var priceId = PriceIdFor(plan, newCycle)
                      ?? throw new InvalidOperationException($"A(z) {PlanPricing.CycleLabel(newCycle)} ciklushoz nincs Stripe ár.");

        if (IsUpgrade(row.Cycle, newCycle))
            await UpgradeNowAsync(row, priceId, newCycle);
        else
            await SchedulePeriodEndCycleChangeAsync(row, priceId, newCycle);
    }

    /// <summary>
    /// Azonnali felfelé váltás. A billing_cycle_anchor=now azért kell, hogy az új, hosszabb
    /// időszak MOST induljon — anélkül a régi ciklus végén fordulna, és a partner nem azt kapná,
    /// amit megvett. A proration_behavior=always_invoice azonnal ki is számlázza a különbözetet,
    /// a payment_behavior=error_if_incomplete pedig hibát dob sikertelen terhelésnél, hogy a
    /// partner rögtön értesüljön róla, ne csendben csússzon past_due állapotba.
    /// </summary>
    private async Task UpgradeNowAsync(Subscription row, string priceId, BillingCycle newCycle)
    {
        var subscriptions = new Stripe.SubscriptionService();
        var stripeSub = await subscriptions.GetAsync(row.StripeSubscriptionId);
        await ReleaseScheduleAsync(row, stripeSub);

        var updated = await subscriptions.UpdateAsync(row.StripeSubscriptionId, new Stripe.SubscriptionUpdateOptions
        {
            Items = new List<Stripe.SubscriptionItemOptions>
            {
                new() { Id = stripeSub.Items.Data[0].Id, Price = priceId }
            },
            ProrationBehavior = "always_invoice",
            BillingCycleAnchor = Stripe.SubscriptionBillingCycleAnchor.Now,
            PaymentBehavior = "error_if_incomplete",
            CancelAtPeriodEnd = false,
            Metadata = new Dictionary<string, string> { ["cycle"] = newCycle.ToString() }
        });

        row.Cycle = newCycle;
        row.PendingCycle = null;
        row.CancelAtPeriodEnd = false;
        row.CancelReason = null;
        row.CurrentPeriodEndUtc = updated.Items?.Data?.FirstOrDefault()?.CurrentPeriodEnd;
        await _db.SaveChangesAsync();

        await _log.InfoAsync("SubscriptionChangeService.UpgradeNow", "CycleChange",
            $"Partner #{row.PartnerId} azonnal {PlanPricing.CycleLabel(newCycle)} ciklusra váltott ({row.StripeSubscriptionId}).");
    }

    /// <summary>
    /// Lefelé váltás a jelenlegi időszak végére. Az első fázis a MÁR FUTÓ ciklus a periódus
    /// végéig (ezt vissza kell küldeni a Stripe-nak, különben törölné), a második fázis már az
    /// új, rövidebb ciklus ára. Az end_behavior=release miatt a schedule a második fázis után
    /// elengedi az előfizetést, ami onnantól magától fordul tovább az új cikluson.
    /// </summary>
    private async Task SchedulePeriodEndCycleChangeAsync(Subscription row, string priceId, BillingCycle newCycle)
    {
        var schedules = new Stripe.SubscriptionScheduleService();
        var stripeSub = await new Stripe.SubscriptionService().GetAsync(row.StripeSubscriptionId);

        var schedule = string.IsNullOrEmpty(stripeSub.ScheduleId)
            ? await schedules.CreateAsync(new Stripe.SubscriptionScheduleCreateOptions { FromSubscription = row.StripeSubscriptionId })
            : await schedules.GetAsync(stripeSub.ScheduleId);

        var current = schedule.Phases[^1];
        schedule = await schedules.UpdateAsync(schedule.Id, new Stripe.SubscriptionScheduleUpdateOptions
        {
            EndBehavior = "release",
            Phases = new List<Stripe.SubscriptionSchedulePhaseOptions>
            {
                new()
                {
                    StartDate = current.StartDate,
                    EndDate = current.EndDate,
                    Items = current.Items.Select(i => new Stripe.SubscriptionSchedulePhaseItemOptions
                    {
                        Price = i.PriceId,
                        Quantity = i.Quantity
                    }).ToList(),
                    ProrationBehavior = "none"
                },
                new()
                {
                    Items = new List<Stripe.SubscriptionSchedulePhaseItemOptions> { new() { Price = priceId, Quantity = 1 } },
                    Duration = new Stripe.SubscriptionSchedulePhaseDurationOptions
                    {
                        Interval = newCycle == BillingCycle.Yearly ? "year" : "month",
                        IntervalCount = newCycle == BillingCycle.HalfYear ? 6 : 1
                    },
                    ProrationBehavior = "none"
                }
            }
        });

        row.PendingCycle = newCycle;
        row.StripeScheduleId = schedule.Id;
        row.CancelAtPeriodEnd = false;
        row.CancelReason = null;
        await _db.SaveChangesAsync();

        await _log.InfoAsync("SubscriptionChangeService.SchedulePeriodEndCycleChange", "CycleChange",
            $"Partner #{row.PartnerId} az időszak végén {PlanPricing.CycleLabel(newCycle)} ciklusra vált ({schedule.Id}).");
    }

    // ---------- Lemondás / folytatás ----------

    /// <summary>
    /// Az időszak végén szűnik meg: a partner a kifizetett napokat végig használhatja, és csak
    /// utána esik vissza az Alap csomagra (azt a customer.subscription.deleted webhook nyitja meg).
    /// </summary>
    public async Task CancelAtPeriodEndAsync(Subscription row, string reason)
    {
        var subscriptions = new Stripe.SubscriptionService();
        var stripeSub = await subscriptions.GetAsync(row.StripeSubscriptionId);
        await ReleaseScheduleAsync(row, stripeSub);

        await subscriptions.UpdateAsync(row.StripeSubscriptionId, new Stripe.SubscriptionUpdateOptions
        {
            CancelAtPeriodEnd = true,
            CancellationDetails = new Stripe.SubscriptionCancellationDetailsOptions { Comment = reason }
        });

        row.CancelAtPeriodEnd = true;
        row.PendingCycle = null;
        row.CancelReason = reason;
        await _db.SaveChangesAsync();

        await _log.InfoAsync("SubscriptionChangeService.CancelAtPeriodEnd", "Cancel",
            $"Partner #{row.PartnerId} előfizetése az időszak végén megszűnik. Indok: {reason}");
    }

    /// <summary>
    /// Visszavonja az időszak végére ütemezett lemondást vagy ciklusváltást. A partner ugyanazt
    /// az előfizetést folytatja — ÚJ FIZETÉS NÉLKÜL, mert a Stripe oldalán az előfizetés végig élt.
    /// </summary>
    public async Task ResumeAsync(Subscription row)
    {
        var subscriptions = new Stripe.SubscriptionService();
        var stripeSub = await subscriptions.GetAsync(row.StripeSubscriptionId);
        await ReleaseScheduleAsync(row, stripeSub);

        if (stripeSub.CancelAtPeriodEnd)
            await subscriptions.UpdateAsync(row.StripeSubscriptionId,
                new Stripe.SubscriptionUpdateOptions { CancelAtPeriodEnd = false });

        row.CancelAtPeriodEnd = false;
        row.PendingCycle = null;
        row.CancelReason = null;
        await _db.SaveChangesAsync();

        await _log.InfoAsync("SubscriptionChangeService.Resume", "Resume",
            $"Partner #{row.PartnerId} visszavonta a lemondást/ütemezett váltást ({row.StripeSubscriptionId}).");
    }

    /// <summary>Azonnali megszüntetés (fióktörléskor) — itt nincs türelmi idő.</summary>
    public async Task CancelNowAsync(Subscription row, string reason)
    {
        if (row.Provider == PaymentProvider.Stripe && !string.IsNullOrEmpty(row.StripeSubscriptionId))
        {
            var subscriptions = new Stripe.SubscriptionService();
            var stripeSub = await subscriptions.GetAsync(row.StripeSubscriptionId);
            await ReleaseScheduleAsync(row, stripeSub);
            if (stripeSub.Status != "canceled")
                await subscriptions.CancelAsync(row.StripeSubscriptionId, new Stripe.SubscriptionCancelOptions());
        }

        row.Status = SubscriptionStatus.Cancelled;
        row.CancelledAtUtc = DateTime.UtcNow;
        row.CancelAtPeriodEnd = false;
        row.PendingCycle = null;
        row.CancelReason = reason;
        await _db.SaveChangesAsync();
    }

    /// <summary>
    /// A megszűnt fizetős előfizetés után az Alap (ingyenes) csomagra teszi a partnert, hogy a
    /// csomagválasztó ne zárja ki. Ha már van érvényes sora, nem csinál semmit.
    /// </summary>
    public async Task<bool> FallBackToFreeAsync(int partnerId)
    {
        var hasActive = await _db.Subscriptions.AnyAsync(s => s.PartnerId == partnerId &&
            (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Paused));
        if (hasActive) return false;

        var free = await _db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Kind == PlanKind.Free);
        if (free is null) return false;

        _db.Subscriptions.Add(new Subscription
        {
            PartnerId = partnerId,
            PlanId = free.Id,
            Cycle = BillingCycle.Monthly,
            Provider = PaymentProvider.Manual,
            Status = SubscriptionStatus.Active
        });
        await _db.SaveChangesAsync();

        await _log.InfoAsync("SubscriptionChangeService.FallBackToFree", "Downgrade",
            $"Partner #{partnerId} a lejárt előfizetés után az Alap csomagra került.");
        return true;
    }

    /// <summary>
    /// Elengedi a függő Subscription Schedule-t. Amíg egy schedule aktív, a Stripe korlátozza az
    /// előfizetés közvetlen módosítását — ezért minden váltás előtt ez fut le. A hibát csak
    /// naplózzuk: ha a schedule már elengedett vagy törölt, a hívás úgyis fölösleges volt.
    /// </summary>
    private async Task ReleaseScheduleAsync(Subscription row, Stripe.Subscription stripeSub)
    {
        row.PendingCycle = null;
        row.StripeScheduleId = null;
        if (string.IsNullOrEmpty(stripeSub.ScheduleId)) return;

        try
        {
            await new Stripe.SubscriptionScheduleService().ReleaseAsync(stripeSub.ScheduleId);
        }
        catch (Stripe.StripeException ex)
        {
            await _log.WarnAsync("SubscriptionChangeService.ReleaseSchedule", "StripeWarning",
                $"A(z) {stripeSub.ScheduleId} ütemezés elengedése nem sikerült: {ex.Message}");
        }
    }
}
