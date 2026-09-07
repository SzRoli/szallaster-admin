using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

public enum BillingCycle
{
    Monthly = 0,
    HalfYear = 1,
    Yearly = 2
}

public enum SubscriptionStatus
{
    Active = 0,
    Cancelled = 1,

    /// <summary>Admin által szüneteltetve (Stripe pause_collection) — a partner továbbra is
    /// használhatja az appot, csak a Stripe-terhelés áll le, amíg fel nem oldják.</summary>
    Paused = 2
}

public enum PaymentProvider
{
    /// <summary>Alap (ingyenes) csomag — nincs fizetés, kézzel indított sor.</summary>
    Manual = 0,

    Stripe = 1
}

/// <summary>
/// Egy Partner adott időszakban érvényes előfizetése. Csomagváltáskor/lemondáskor a
/// régi sor Cancelled-re kerül és új sor jön létre — a történet megmarad. "Az aktív
/// előfizetés" mindig a legfrissebb Status==Active sor (lásd Services/SubscriptionService.cs).
/// </summary>
public class Subscription
{
    public int Id { get; set; }

    public int PartnerId { get; set; }
    public Partner? Partner { get; set; }

    public int PlanId { get; set; }
    public SubscriptionPlan? Plan { get; set; }

    public BillingCycle Cycle { get; set; }

    public PaymentProvider Provider { get; set; }

    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;

    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Stripe-előfizetésnél a webhookból szinkronizált jelenlegi időszak vége.</summary>
    public DateTime? CurrentPeriodEndUtc { get; set; }

    [MaxLength(80)]
    public string? StripeCustomerId { get; set; }

    [MaxLength(80)]
    public string? StripeSubscriptionId { get; set; }

    /// <summary>A Stripe nyers állapota (pl. "active", "past_due") — a webhookból pillanatkép,
    /// admin-láthatósághoz. A saját Status mezőnk türelmi idővel kezeli a "past_due"-t
    /// (lásd StripeWebhookController) — ez a mező mutatja, ha épp fizetési gond van.</summary>
    [MaxLength(30)]
    public string? StripeStatus { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? CancelledAtUtc { get; set; }

    /// <summary>Lemondás a jelenlegi időszak végén (Stripe cancel_at_period_end) — a Status
    /// addig Active marad, a tényleges megszűnést a customer.subscription.deleted webhook zárja le.
    /// Akkor is ez áll be, ha a partner az Alap (ingyenes) csomagra vált: a Prémium kifut az
    /// időszak végéig, és a webhook nyitja meg utána az ingyenes sort.</summary>
    public bool CancelAtPeriodEnd { get; set; }

    /// <summary>Az időszak végére ütemezett ciklusváltás (leértékelés, pl. éves → havi). A Stripe
    /// oldalán egy Subscription Schedule tartja nyilván; a váltás megtörténtét a webhook írja be
    /// a Cycle mezőbe, és ilyenkor ez a mező visszaáll null-ra. Felfelé váltásnál (havi → éves)
    /// nincs ütemezés: az azonnal, időarányos elszámolással megtörténik.</summary>
    public BillingCycle? PendingCycle { get; set; }

    /// <summary>Az ütemezett ciklusváltást végrehajtó Stripe Subscription Schedule azonosítója.</summary>
    [MaxLength(80)]
    public string? StripeScheduleId { get; set; }

    /// <summary>A partner által választott indok a lemondáskor — a support-levélbe kerül,
    /// és itt marad meg, hogy visszamenőleg is látszódjon, miért mondtak le.</summary>
    [MaxLength(1000)]
    public string? CancelReason { get; set; }
}
