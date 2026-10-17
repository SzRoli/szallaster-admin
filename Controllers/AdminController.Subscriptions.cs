using foglalas.Models;
using foglalas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace foglalas.Controllers;

/// <summary>
/// Admin előfizetés-kezelés: dátum-módosítás, szüneteltetés, lemondás — Stripe-előfizetésnél
/// mindig a Stripe API-n keresztül, majd a helyi sort is közvetlenül frissítjük (nem várunk meg
/// a webhookra), hogy a felület azonnal helyes állapotot mutasson, függetlenül a webhook-kézbesítés
/// esetleges késésétől/hibájától. A webhook (StripeWebhookController) ettől függetlenül továbbra is
/// szinkronban tartja a sort — ha eltérés lenne, a következő webhook-esemény felülírja a helyeset.
/// </summary>
public partial class AdminController
{
    public async Task<IActionResult> Subscriptions(string? q)
    {
        var query = _db.Subscriptions.AsNoTracking()
            .Include(s => s.Plan)
            .Include(s => s.Partner)
            .OrderByDescending(s => s.CreatedAtUtc)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var needle = q.Trim().ToLowerInvariant();
            query = query.Where(s =>
                (s.Partner!.Email.ToLower().Contains(needle)) ||
                (s.Partner!.DisplayName != null && s.Partner.DisplayName!.ToLower().Contains(needle)));
        }

        var rows = await query.Take(500).ToListAsync();
        ViewData["Query"] = q;

        if (TempData["Message"] is string msg) ViewData["Message"] = msg;
        if (TempData["Error"] is string err) ViewData["Error"] = err;

        return View(rows);
    }

    /// <summary>
    /// Belépés a partner admin-felületére: az admin a partner nevében dolgozhat (mindent lát és
    /// szerkeszthet, amit a partner), a felső sávból bármikor visszaléphet. Admin fiókba nem
    /// lehet így belépni.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Impersonate(int partnerId, [FromServices] IOptions<AdminOptions> adminOptions)
    {
        var self = User.GetPartnerId();
        var target = await _db.Partners.FirstOrDefaultAsync(p => p.Id == partnerId);
        var admin = await _db.Partners.FirstOrDefaultAsync(p => p.Id == self);
        if (target is null || admin is null)
        {
            TempData["Error"] = "A partner nem található.";
            return RedirectToAction(nameof(Subscriptions));
        }
        if (target.Id == admin.Id || adminOptions.Value.IsAdmin(target.Email))
        {
            TempData["Error"] = "Admin fiók felületére nem lehet partnerként belépni.";
            return RedirectToAction(nameof(Subscriptions));
        }

        await _log.InfoAsync("AdminController.Impersonate", "Impersonate",
            $"Admin ({admin.Email}) belépett a partner felületére: {target.Email} (#{target.Id}).");
        await Impersonation.SignInPartnerAsync(HttpContext, target, adminOptions.Value, isPersistent: false, impersonator: admin);
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubscriptionSetDate(int id, DateTime newDate, [FromServices] IOptions<StripeOptions> stripeOptions)
    {
        var sub = await _db.Subscriptions.FindAsync(id);
        if (sub is null || sub.Provider != PaymentProvider.Stripe || string.IsNullOrEmpty(sub.StripeSubscriptionId))
        {
            TempData["Error"] = "Csak Stripe-előfizetésnél állítható a dátum.";
            return RedirectToAction(nameof(Subscriptions));
        }

        var newDateUtc = DateTime.SpecifyKind(newDate, DateTimeKind.Utc);
        if (newDateUtc <= DateTime.UtcNow)
        {
            TempData["Error"] = "Csak jövőbeli dátum adható meg.";
            return RedirectToAction(nameof(Subscriptions));
        }

        var stripe = stripeOptions.Value;
        if (!stripe.IsConfigured)
        {
            TempData["Error"] = "A Stripe nincs beállítva.";
            return RedirectToAction(nameof(Subscriptions));
        }

        try
        {
            // trial_end + proration_behavior=none: a következő terhelés dátuma toldódik/rövidül,
            // de a mostani kártyát nem terheli és nem is ír jóvá semmit a Stripe.
            await new Stripe.SubscriptionService().UpdateAsync(sub.StripeSubscriptionId, new Stripe.SubscriptionUpdateOptions
            {
                TrialEnd = newDateUtc,
                ProrationBehavior = "none"
            });
        }
        catch (Stripe.StripeException ex)
        {
            await _log.ErrorAsync("AdminController.SubscriptionSetDate", "StripeError", $"Előfizetés #{id} dátum-módosítása sikertelen.", ex);
            TempData["Error"] = $"Stripe hiba: {ex.Message}";
            return RedirectToAction(nameof(Subscriptions));
        }

        sub.CurrentPeriodEndUtc = newDateUtc;
        await _db.SaveChangesAsync();

        await _log.InfoAsync("AdminController.SubscriptionSetDate", "DateChanged",
            $"Előfizetés #{id} ({sub.StripeSubscriptionId}) új dátuma: {newDateUtc:yyyy-MM-dd}.");
        TempData["Message"] = "A dátum frissítve.";
        return RedirectToAction(nameof(Subscriptions));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubscriptionPause(int id, [FromServices] IOptions<StripeOptions> stripeOptions)
    {
        var sub = await _db.Subscriptions.FindAsync(id);
        if (sub is null)
        {
            TempData["Error"] = "Nem található előfizetés.";
            return RedirectToAction(nameof(Subscriptions));
        }

        if (sub.Provider == PaymentProvider.Stripe && !string.IsNullOrEmpty(sub.StripeSubscriptionId))
        {
            var stripe = stripeOptions.Value;
            if (!stripe.IsConfigured)
            {
                TempData["Error"] = "A Stripe nincs beállítva.";
                return RedirectToAction(nameof(Subscriptions));
            }

            try
            {
                await new Stripe.SubscriptionService().UpdateAsync(sub.StripeSubscriptionId, new Stripe.SubscriptionUpdateOptions
                {
                    PauseCollection = new Stripe.SubscriptionPauseCollectionOptions { Behavior = "void" }
                });
            }
            catch (Stripe.StripeException ex)
            {
                await _log.ErrorAsync("AdminController.SubscriptionPause", "StripeError", $"Előfizetés #{id} szüneteltetése sikertelen.", ex);
                TempData["Error"] = $"Stripe hiba: {ex.Message}";
                return RedirectToAction(nameof(Subscriptions));
            }
        }

        sub.Status = SubscriptionStatus.Paused;
        await _db.SaveChangesAsync();

        await _log.InfoAsync("AdminController.SubscriptionPause", "Paused", $"Előfizetés #{id} szüneteltetve.");
        TempData["Message"] = "Az előfizetés szüneteltetve — a partner továbbra is használhatja az appot.";
        return RedirectToAction(nameof(Subscriptions));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubscriptionResume(int id, [FromServices] IOptions<StripeOptions> stripeOptions)
    {
        var sub = await _db.Subscriptions.FindAsync(id);
        if (sub is null)
        {
            TempData["Error"] = "Nem található előfizetés.";
            return RedirectToAction(nameof(Subscriptions));
        }

        if (sub.Provider == PaymentProvider.Stripe && !string.IsNullOrEmpty(sub.StripeSubscriptionId))
        {
            var stripe = stripeOptions.Value;
            if (!stripe.IsConfigured)
            {
                TempData["Error"] = "A Stripe nincs beállítva.";
                return RedirectToAction(nameof(Subscriptions));
            }

            try
            {
                // A pause_collection feloldásához a Stripe API-nak üres string kell — ez a strict
                // típusos SubscriptionUpdateOptions-szel nem fejezhető ki, ezért ExtraParams-szal küldjük.
                var options = new Stripe.SubscriptionUpdateOptions();
                options.AddExtraParam("pause_collection", "");
                await new Stripe.SubscriptionService().UpdateAsync(sub.StripeSubscriptionId, options);
            }
            catch (Stripe.StripeException ex)
            {
                await _log.ErrorAsync("AdminController.SubscriptionResume", "StripeError", $"Előfizetés #{id} feloldása sikertelen.", ex);
                TempData["Error"] = $"Stripe hiba: {ex.Message}";
                return RedirectToAction(nameof(Subscriptions));
            }
        }

        sub.Status = SubscriptionStatus.Active;
        await _db.SaveChangesAsync();

        await _log.InfoAsync("AdminController.SubscriptionResume", "Resumed", $"Előfizetés #{id} feloldva.");
        TempData["Message"] = "Az előfizetés újra aktív.";
        return RedirectToAction(nameof(Subscriptions));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubscriptionCancel(int id, [FromServices] IOptions<StripeOptions> stripeOptions)
    {
        var sub = await _db.Subscriptions.FindAsync(id);
        if (sub is null)
        {
            TempData["Error"] = "Nem található előfizetés.";
            return RedirectToAction(nameof(Subscriptions));
        }

        if (sub.Provider == PaymentProvider.Stripe && !string.IsNullOrEmpty(sub.StripeSubscriptionId))
        {
            var stripe = stripeOptions.Value;
            if (!stripe.IsConfigured)
            {
                TempData["Error"] = "A Stripe nincs beállítva.";
                return RedirectToAction(nameof(Subscriptions));
            }

            try
            {
                // A jelenlegi (kifizetett) időszak végéig még használhatja — nem azonnali lemondás.
                await new Stripe.SubscriptionService().UpdateAsync(sub.StripeSubscriptionId, new Stripe.SubscriptionUpdateOptions
                {
                    CancelAtPeriodEnd = true
                });
            }
            catch (Stripe.StripeException ex)
            {
                await _log.ErrorAsync("AdminController.SubscriptionCancel", "StripeError", $"Előfizetés #{id} lemondása sikertelen.", ex);
                TempData["Error"] = $"Stripe hiba: {ex.Message}";
                return RedirectToAction(nameof(Subscriptions));
            }

            sub.CancelAtPeriodEnd = true;
            await _db.SaveChangesAsync();
            TempData["Message"] = "A lemondás a jelenlegi időszak végén lép életbe.";
        }
        else
        {
            // Alap (Manual) csomagnál nincs fix, kifizetett időszak — azonnal lezárjuk.
            sub.Status = SubscriptionStatus.Cancelled;
            sub.CancelledAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            TempData["Message"] = "Az előfizetés lemondva.";
        }

        await _log.InfoAsync("AdminController.SubscriptionCancel", "Cancelled", $"Előfizetés #{id} lemondva.");
        return RedirectToAction(nameof(Subscriptions));
    }
}
