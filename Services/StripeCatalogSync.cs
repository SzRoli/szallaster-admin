using foglalas.Data;
using foglalas.Models;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Services;

/// <summary>
/// Induláskor, idempotensen létrehozza a Prémium csomag Stripe Price-ait (havi/féléves/éves),
/// és elmenti a Price ID-kat a SubscriptionPlan sorra — nincs szükség kézi Dashboard-lépésre.
/// FONTOS: a HUF a Stripe-nál NEM nulla-tizedesjegyű pénznem (a JPY/KRW-vel ellentétben),
/// tehát a unit_amount fillérben értendő — a forint-összeget itt szorozzuk *100-zal.
/// </summary>
public static class StripeCatalogSync
{
    public static async Task EnsureAsync(AppDbContext db, StripeOptions stripe)
    {
        if (!stripe.IsConfigured) return;

        var premium = await db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Kind == PlanKind.Paid);
        if (premium is null) return;

        // Teszt→éles kulcsváltáskor a DB-ben maradt Price ID-k a MÁSIK Stripe-módban jöttek létre:
        // az új kulcs nem látja őket, és a Checkout "resource_missing" hibával elszállna. Ezért a
        // mentett azonosítót induláskor ellenőrizzük, és ha idegen, mindhármat kinullázzuk — lentebb
        // újra létrejönnek, immár az aktuális mód alatt.
        var saved = premium.StripePriceIdMonthly ?? premium.StripePriceIdHalfYear ?? premium.StripePriceIdYearly;
        if (saved is not null && !await ExistsAsync(() => new Stripe.PriceService().GetAsync(saved)))
        {
            premium.StripePriceIdMonthly = null;
            premium.StripePriceIdHalfYear = null;
            premium.StripePriceIdYearly = null;
        }

        if (premium.StripePriceIdMonthly is not null && premium.StripePriceIdHalfYear is not null && premium.StripePriceIdYearly is not null)
            return;

        var productId = await ResolveProductIdAsync(stripe, premium);
        var priceService = new Stripe.PriceService();

        async Task<string> CreatePriceAsync(string label, int forintAmount, string interval, long intervalCount) =>
            (await priceService.CreateAsync(new Stripe.PriceCreateOptions
            {
                Product = productId,
                Currency = "huf",
                UnitAmount = forintAmount * 100L,
                Recurring = new Stripe.PriceRecurringOptions { Interval = interval, IntervalCount = intervalCount },
                Nickname = label
            })).Id;

        premium.StripePriceIdMonthly ??= await CreatePriceAsync("Havi", premium.MonthlyFee, "month", 1);
        premium.StripePriceIdHalfYear ??= await CreatePriceAsync("Féléves", PlanPricing.TotalPrice(premium, BillingCycle.HalfYear), "month", 6);
        premium.StripePriceIdYearly ??= await CreatePriceAsync("Éves", PlanPricing.TotalPrice(premium, BillingCycle.Yearly), "year", 1);

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// A Stripe:ProductId-ben megadott terméket használjuk, ha az aktuális módban létezik és aktív;
    /// különben (üres beállítás, elgépelés, teszt/éles eltérés) létrehozunk egyet, hogy az indulás
    /// ne dőljön el egyetlen konfigurációs értéken.
    /// </summary>
    private static async Task<string> ResolveProductIdAsync(StripeOptions stripe, SubscriptionPlan premium)
    {
        if (!string.IsNullOrWhiteSpace(stripe.ProductId))
        {
            var configured = await TryGetAsync(() => new Stripe.ProductService().GetAsync(stripe.ProductId));
            if (configured is { Active: true }) return configured.Id;
        }

        var product = await new Stripe.ProductService().CreateAsync(new Stripe.ProductCreateOptions
        {
            Name = premium.Name,
            Metadata = new Dictionary<string, string> { ["planId"] = premium.Id.ToString() }
        });
        return product.Id;
    }

    private static async Task<bool> ExistsAsync<T>(Func<Task<T>> fetch) where T : class =>
        await TryGetAsync(fetch) is not null;

    /// <summary>Lekéri az erőforrást, vagy null-t ad, ha az aktuális kulcs nem látja.</summary>
    private static async Task<T?> TryGetAsync<T>(Func<Task<T>> fetch) where T : class
    {
        try
        {
            return await fetch();
        }
        catch (Stripe.StripeException ex) when (ex.StripeError?.Code == "resource_missing")
        {
            return null;
        }
    }
}
