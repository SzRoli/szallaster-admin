using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe.Checkout;

namespace foglalas.Controllers;

[Authorize]
public class SubscriptionController : Controller
{
    private readonly AppDbContext _db;
    private readonly SubscriptionService _subscriptions;
    private readonly SubscriptionChangeService _changes;
    private readonly IEmailSender _email;
    private readonly IActivityLogger _log;
    private readonly StripeOptions _stripe;
    private readonly AppOptions _app;

    public SubscriptionController(AppDbContext db, SubscriptionService subscriptions, SubscriptionChangeService changes,
        IEmailSender email, IActivityLogger log, IOptions<StripeOptions> stripe, IOptions<AppOptions> app)
    {
        _db = db;
        _subscriptions = subscriptions;
        _changes = changes;
        _email = email;
        _log = log;
        _stripe = stripe.Value;
        _app = app.Value;
    }

    public async Task<IActionResult> Index()
    {
        var partnerId = User.GetPartnerId()!.Value;
        var partner = await _db.Partners.AsNoTracking().FirstAsync(p => p.Id == partnerId);

        var vm = new SubscriptionIndexVm
        {
            Trial = SubscriptionService.GetTrialStatus(partner),
            Active = await _subscriptions.GetActiveAsync(partnerId),
            Plans = await _db.SubscriptionPlans.AsNoTracking().OrderBy(p => p.SortOrder).ToListAsync(),
            StripeConfigured = _stripe.IsConfigured
        };

        if (TempData["Message"] is string msg) ViewData["Message"] = msg;
        if (TempData["Error"] is string err) ViewData["Error"] = err;

        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChooseFree(int planId)
    {
        var partnerId = User.GetPartnerId()!.Value;
        var plan = await _db.SubscriptionPlans.FindAsync(planId);
        if (plan is null || plan.Kind != PlanKind.Free)
        {
            TempData["Error"] = "Érvénytelen csomag.";
            return RedirectToAction(nameof(Index));
        }

        // Fizetős előfizetésről NEM lehet azonnal lelépni: a partner a már kifizetett időszakot
        // végig használhatja, és csak annak a végén vált át az Alap csomagra. Az ingyenes sort
        // ilyenkor nem itt nyitjuk meg, hanem a customer.subscription.deleted webhook, amikor a
        // Stripe-előfizetés ténylegesen lejárt.
        var stripeSub = await ActiveStripeSubscriptionAsync(partnerId);
        if (stripeSub is not null)
        {
            try
            {
                await _changes.CancelAtPeriodEndAsync(stripeSub, "Váltás az Alap csomagra");
            }
            catch (Stripe.StripeException ex)
            {
                await _log.ErrorAsync("SubscriptionController.ChooseFree", "StripeError",
                    $"Partner #{partnerId} Alap csomagra váltása sikertelen.", ex);
                TempData["Error"] = $"A váltás nem sikerült: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }

            TempData["Message"] = $"A Prémium csomagod {FormatPeriodEnd(stripeSub.CurrentPeriodEndUtc)} marad aktív, " +
                                  "utána automatikusan az Alap csomagra váltunk. Addig bármikor meggondolhatod magad.";
            return RedirectToAction(nameof(Index));
        }

        await CancelActiveAsync(partnerId);

        _db.Subscriptions.Add(new Subscription
        {
            PartnerId = partnerId,
            PlanId = plan.Id,
            Cycle = BillingCycle.Monthly,
            Provider = PaymentProvider.Manual,
            Status = SubscriptionStatus.Active
        });
        await _db.SaveChangesAsync();

        await _log.InfoAsync("SubscriptionController.ChooseFree", "Subscribe", $"Partner #{partnerId} az Alap csomagot választotta.");

        TempData["Message"] = "Az Alap csomag aktiválva — bármikor válthatsz Prémiumra.";
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> StartCheckout(int planId, BillingCycle cycle)
    {
        var partnerId = User.GetPartnerId()!.Value;
        var partner = await _db.Partners.FirstAsync(p => p.Id == partnerId);
        var plan = await _db.SubscriptionPlans.FindAsync(planId);

        if (plan is null || plan.Kind != PlanKind.Paid || !_stripe.IsConfigured)
        {
            TempData["Error"] = "Az online előfizetés jelenleg nem elérhető.";
            return RedirectToAction(nameof(Index));
        }

        // Élő Stripe-előfizetésnél SOHA nem indítunk új Checkoutot: az egy második, párhuzamos
        // előfizetést nyitna, és a partnert kétszer terhelnénk. Helyette a meglévőt módosítjuk.
        var existing = await ActiveStripeSubscriptionAsync(partnerId);
        if (existing is not null)
            return await ChangeExistingAsync(existing, plan, cycle);

        var priceId = SubscriptionChangeService.PriceIdFor(plan, cycle);
        if (string.IsNullOrEmpty(priceId))
        {
            TempData["Error"] = "Ez az előfizetési ciklus jelenleg nem elérhető — próbáld meg később.";
            return RedirectToAction(nameof(Index));
        }

        var baseUrl = $"{Request.Scheme}://{Request.Host}";

        var customerId = await GetOrCreateStripeCustomerAsync(partner);

        var sessionOptions = new SessionCreateOptions
        {
            Mode = "subscription",
            Customer = customerId,
            LineItems = new List<SessionLineItemOptions> { new() { Price = priceId, Quantity = 1 } },
            SuccessUrl = $"{baseUrl}/Subscription/CheckoutSuccess",
            CancelUrl = $"{baseUrl}/Subscription/CheckoutCancelled",
            ClientReferenceId = partnerId.ToString(),
            SubscriptionData = new SessionSubscriptionDataOptions
            {
                Metadata = new Dictionary<string, string>
                {
                    ["partnerId"] = partnerId.ToString(),
                    ["planId"] = plan.Id.ToString(),
                    ["cycle"] = cycle.ToString()
                }
            }
        };

        var session = await new SessionService().CreateAsync(sessionOptions);

        await _log.InfoAsync("SubscriptionController.StartCheckout", "Checkout",
            $"Partner #{partnerId} Stripe checkout indítva ({plan.Name}, {cycle}).");

        return Redirect(session.Url);
    }

    /// <summary>
    /// Meglévő előfizetés módosítása — mindhárom eset fizetés nélkül vagy időarányos elszámolással:
    ///  - ugyanaz a ciklus, de volt ütemezett lemondás/váltás → visszavonjuk, ÚJRA FIZETNI NEM KELL,
    ///  - hosszabb ciklus → azonnal, a bennmaradt napok időarányos jóváírásával,
    ///  - rövidebb ciklus → a már kifizetett időszak végén lép életbe.
    /// </summary>
    private async Task<IActionResult> ChangeExistingAsync(Subscription active, SubscriptionPlan plan, BillingCycle cycle)
    {
        try
        {
            if (cycle == active.Cycle)
            {
                if (!active.CancelAtPeriodEnd && active.PendingCycle is null)
                {
                    TempData["Message"] = "Ez már a jelenlegi előfizetésed — nincs teendő.";
                    return RedirectToAction(nameof(Index));
                }

                await _changes.ResumeAsync(active);
                TempData["Message"] = "Visszavontuk a lemondást — az előfizetésed változatlanul folytatódik, " +
                                      "és nem kell újra fizetned.";
                return RedirectToAction(nameof(Index));
            }

            var isUpgrade = SubscriptionChangeService.IsUpgrade(active.Cycle, cycle);
            await _changes.ChangeCycleAsync(active, plan, cycle);

            TempData["Message"] = isUpgrade
                ? $"Átváltottunk {PlanPricing.CycleLabel(cycle).ToLowerInvariant()} előfizetésre. A korábbi ciklusból " +
                  "hátralévő időt jóváírtuk, így csak a különbözetet terheltük."
                : $"A jelenlegi előfizetésed {FormatPeriodEnd(active.CurrentPeriodEndUtc)} tart, " +
                  $"utána automatikusan {PlanPricing.CycleLabel(cycle).ToLowerInvariant()} előfizetésre váltunk.";
        }
        catch (Stripe.StripeException ex)
        {
            await _log.ErrorAsync("SubscriptionController.ChangeExisting", "StripeError",
                $"Partner #{active.PartnerId} ciklusváltása sikertelen ({active.StripeSubscriptionId}).", ex);
            TempData["Error"] = $"A váltás nem sikerült: {ex.Message}";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Piros "Előfizetés megszüntetése" gomb. Fizetős előfizetésnél a partner a már kifizetett
    /// időszak végéig használhatja a rendszert, és csak utána esik vissza az Alap csomagra;
    /// ingyenes csomagnál azonnal lezárul. Az indoklás a supportnak is kimegy.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelSubscription(string? reason, string? comment)
    {
        var partnerId = User.GetPartnerId()!.Value;
        var partner = await _db.Partners.FirstAsync(p => p.Id == partnerId);

        var text = CancellationReasons.Normalize(CancellationReasons.Subscription, reason, comment);
        if (text is null)
        {
            TempData["Error"] = "Válaszd ki, miért mondod le az előfizetést.";
            return RedirectToAction(nameof(Index));
        }

        var active = await TrackedActiveAsync(partnerId);
        if (active is null)
        {
            TempData["Error"] = "Jelenleg nincs aktív előfizetésed.";
            return RedirectToAction(nameof(Index));
        }

        if (active.Provider == PaymentProvider.Stripe && !string.IsNullOrEmpty(active.StripeSubscriptionId))
        {
            try
            {
                await _changes.CancelAtPeriodEndAsync(active, text);
            }
            catch (Stripe.StripeException ex)
            {
                await _log.ErrorAsync("SubscriptionController.CancelSubscription", "StripeError",
                    $"Partner #{partnerId} lemondása sikertelen ({active.StripeSubscriptionId}).", ex);
                TempData["Error"] = $"A lemondás nem sikerült: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }

            TempData["Message"] = $"Az előfizetésed {FormatPeriodEnd(active.CurrentPeriodEndUtc)} marad aktív, " +
                                  "utána az Alap csomagra váltunk. Addig bármikor visszavonhatod a lemondást.";
        }
        else
        {
            active.Status = SubscriptionStatus.Cancelled;
            active.CancelledAtUtc = DateTime.UtcNow;
            active.CancelReason = text;
            await _db.SaveChangesAsync();

            TempData["Message"] = "Az előfizetésed megszűnt.";
        }

        await _log.InfoAsync("SubscriptionController.CancelSubscription", "Cancel",
            $"Partner #{partnerId} lemondta az előfizetését. Indok: {text}");
        await SendSupportNoticeAsync(partner, "Előfizetés lemondása", text, active);

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Piros "Fiók törlése" gomb. A fiókot azonnal deaktiváljuk (a belépés ettől kezdve meg van
    /// tagadva) és a Stripe-előfizetést is azonnal lemondjuk, az ADATOKAT viszont megtartjuk —
    /// a végleges törlés admin döntése, hogy a foglalás- és jutalék-történet ne vesszen el.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAccount(string? reason, string? comment)
    {
        var partnerId = User.GetPartnerId()!.Value;
        var partner = await _db.Partners.FirstAsync(p => p.Id == partnerId);

        var text = CancellationReasons.Normalize(CancellationReasons.Account, reason, comment);
        if (text is null)
        {
            TempData["Error"] = "Válaszd ki, miért törlöd a fiókodat.";
            return RedirectToAction(nameof(Index));
        }

        var active = await TrackedActiveAsync(partnerId);
        if (active is not null)
        {
            try
            {
                await _changes.CancelNowAsync(active, text);
            }
            catch (Stripe.StripeException ex)
            {
                // A fiókot ettől még deaktiváljuk, de az admin lássa, hogy a Stripe-előfizetés
                // esetleg tovább él, és kézzel kell lezárnia.
                await _log.ErrorAsync("SubscriptionController.DeleteAccount", "StripeError",
                    $"Partner #{partnerId} előfizetésének lezárása sikertelen ({active.StripeSubscriptionId}).", ex);
            }
        }

        partner.IsActive = false;
        partner.DeactivatedAtUtc = DateTime.UtcNow;
        partner.DeactivationReason = text;
        await _db.SaveChangesAsync();

        await _log.WarnAsync("SubscriptionController.DeleteAccount", "AccountDeleted",
            $"Partner #{partnerId} ({partner.Email}) törölte a fiókját. Indok: {text}");
        await SendSupportNoticeAsync(partner, "Fiók törlése", text, active);

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["AccountDeleted"] = "A fiókodat töröltük. Ha meggondolod magad, írj a " +
                                     (_app.SupportEmail ?? "supportnak") + " címre.";
        return RedirectToAction("Login", "Account");
    }

    public IActionResult CheckoutSuccess() => View();

    public IActionResult CheckoutCancelled() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestQuote(string message)
    {
        var partnerId = User.GetPartnerId()!.Value;
        var partner = await _db.Partners.FirstAsync(p => p.Id == partnerId);

        if (string.IsNullOrWhiteSpace(message))
        {
            TempData["Error"] = "Írj pár mondatot, mire lenne szükséged.";
            return RedirectToAction(nameof(Index));
        }

        _db.QuoteRequests.Add(new QuoteRequest { PartnerId = partnerId, Message = message.Trim() });
        await _db.SaveChangesAsync();

        var who = string.IsNullOrWhiteSpace(partner.DisplayName) ? partner.Email : $"{partner.DisplayName} ({partner.Email})";
        var body = $"""
            <p><strong>Egyedi ajánlat kérés</strong></p>
            <p>Feladó: {who}</p>
            <p>Üzenet:</p>
            <p>{System.Net.WebUtility.HtmlEncode(message.Trim()).Replace("\n", "<br/>")}</p>
            """;
        // A kérés akkor is elmentődik a QuoteRequests táblába, ha nincs support cím beállítva.
        if (!string.IsNullOrWhiteSpace(_app.SupportEmail))
            await _email.SendAsync(_app.SupportEmail, $"Egyedi ajánlat kérés — {who}", body);
        else
            await _log.WarnAsync("SubscriptionController.RequestQuote", "NoSupportEmail",
                "Egyedi ajánlat kérés érkezett, de az App:SupportEmail nincs beállítva — a levél nem ment ki.");

        await _log.InfoAsync("SubscriptionController.RequestQuote", "QuoteRequest", $"Partner #{partnerId} egyedi ajánlatot kért.");

        TempData["Message"] = "Köszönjük! Hamarosan felvesszük veled a kapcsolatot.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Segéd ----------

    /// <summary>A partner jelenleg érvényes (Active vagy Paused) előfizetése, KÖVETETT példányként,
    /// hogy módosítható legyen — a SubscriptionService változata szándékosan AsNoTracking.</summary>
    private async Task<Subscription?> TrackedActiveAsync(int partnerId) =>
        await _db.Subscriptions
            .Include(s => s.Plan)
            .Where(s => s.PartnerId == partnerId &&
                        (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Paused))
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync();

    /// <summary>Az élő, Stripe-on futó előfizetés — csak ezen lehet ciklust váltani vagy lemondani.</summary>
    private async Task<Subscription?> ActiveStripeSubscriptionAsync(int partnerId)
    {
        var active = await TrackedActiveAsync(partnerId);
        return active is { Provider: PaymentProvider.Stripe } && !string.IsNullOrEmpty(active.StripeSubscriptionId)
            ? active
            : null;
    }

    private static string FormatPeriodEnd(DateTime? periodEndUtc) =>
        periodEndUtc is null ? "az időszak végéig" : $"{periodEndUtc.Value.ToLocalTime():yyyy. MM. dd}-ig";

    private async Task CancelActiveAsync(int partnerId)
    {
        var active = await _db.Subscriptions
            .Where(s => s.PartnerId == partnerId && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Paused))
            .ToListAsync();
        foreach (var s in active)
        {
            s.Status = SubscriptionStatus.Cancelled;
            s.CancelledAtUtc = DateTime.UtcNow;
        }
    }

    /// <summary>Értesítés a supportnak a partner adataival — lemondásnál és fióktörlésnél is ez megy ki.</summary>
    private async Task SendSupportNoticeAsync(Partner partner, string subject, string reason, Subscription? subscription)
    {
        static string Enc(string? value) => System.Net.WebUtility.HtmlEncode(value ?? "—");

        var rows = new List<string>
        {
            $"<tr><td><strong>Partner</strong></td><td>{Enc(partner.DisplayName)} (#{partner.Id})</td></tr>",
            $"<tr><td><strong>Email</strong></td><td>{Enc(partner.Email)}</td></tr>",
            $"<tr><td><strong>Regisztrált</strong></td><td>{partner.CreatedAtUtc.ToLocalTime():yyyy. MM. dd.}</td></tr>",
            $"<tr><td><strong>Indok</strong></td><td>{Enc(reason)}</td></tr>"
        };

        if (subscription is not null)
        {
            rows.Add($"<tr><td><strong>Csomag</strong></td><td>{Enc(subscription.Plan?.Name)} / {PlanPricing.CycleLabel(subscription.Cycle)}</td></tr>");
            rows.Add($"<tr><td><strong>Időszak vége</strong></td><td>{(subscription.CurrentPeriodEndUtc?.ToLocalTime().ToString("yyyy. MM. dd.") ?? "—")}</td></tr>");
            rows.Add($"<tr><td><strong>Stripe azonosító</strong></td><td>{Enc(subscription.StripeSubscriptionId)}</td></tr>");
        }

        var body = $"""
            <p><strong>{Enc(subject)}</strong></p>
            <table cellpadding="6" style="border-collapse:collapse" border="1">{string.Join("", rows)}</table>
            """;

        if (!string.IsNullOrWhiteSpace(_app.SupportEmail))
            await _email.SendAsync(_app.SupportEmail, $"{subject} — {partner.Email}", body);
        else
            await _log.WarnAsync("SubscriptionController.SendSupportNotice", "NoSupportEmail",
                $"'{subject}' történt, de az App:SupportEmail nincs beállítva — a levél nem ment ki.");
    }

    private async Task<string> GetOrCreateStripeCustomerAsync(Partner partner)
    {
        var existing = await _db.Subscriptions.AsNoTracking()
            .Where(s => s.PartnerId == partner.Id && s.StripeCustomerId != null)
            .OrderByDescending(s => s.CreatedAtUtc)
            .Select(s => s.StripeCustomerId)
            .FirstOrDefaultAsync();
        // Teszt→éles kulcsváltás után a korábbi cus_ azonosító a másik módban él, az aktuális kulcs
        // nem látja — ilyenkor (és a Stripe-on törölt vevőnél) új Customert nyitunk a partnernek.
        if (!string.IsNullOrEmpty(existing))
        {
            try
            {
                var known = await new Stripe.CustomerService().GetAsync(existing);
                if (known.Deleted != true) return existing;
            }
            catch (Stripe.StripeException ex) when (ex.StripeError?.Code == "resource_missing")
            {
            }
        }

        var customer = await new Stripe.CustomerService().CreateAsync(new Stripe.CustomerCreateOptions
        {
            Email = partner.Email,
            Name = partner.DisplayName,
            Metadata = new Dictionary<string, string> { ["partnerId"] = partner.Id.ToString() }
        });
        return customer.Id;
    }
}

public class SubscriptionIndexVm
{
    public TrialStatus Trial { get; set; }
    public Subscription? Active { get; set; }
    public List<SubscriptionPlan> Plans { get; set; } = new();
    public bool StripeConfigured { get; set; }

    /// <summary>Csak Stripe-on futó előfizetésen lehet ciklust váltani, lemondani vagy a lemondást
    /// visszavonni — az Alap (Manual) csomagnál ezek a gombok nem jelennek meg.</summary>
    public bool HasStripeSubscription =>
        Active is { Provider: PaymentProvider.Stripe } && !string.IsNullOrEmpty(Active.StripeSubscriptionId);

    /// <summary>Igaz, ha van bármilyen, az időszak végére ütemezett változás (lemondás vagy ciklusváltás).</summary>
    public bool HasPendingChange => Active is not null && (Active.CancelAtPeriodEnd || Active.PendingCycle is not null);
}
