using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>A csomag jellege — vezérli, hogyan viselkedik a csomagválasztó felületen.</summary>
public enum PlanKind
{
    /// <summary>Ingyenes, azonnal választható — nincs fizetés, csak jutalék.</summary>
    Free = 0,

    /// <summary>Fizetős, Stripe-előfizetésen keresztül.</summary>
    Paid = 1,

    /// <summary>Nincs ára — "Ajánlatot kérek" nyit egy üzenetküldő űrlapot, nem előfizetés.</summary>
    Custom = 2
}

/// <summary>
/// Egy választható előfizetési csomag (Alap / Prémium / Egyedi ajánlat). Az árazási
/// ciklusok (havi/féléves/éves) globális szabállyal számolódnak a MonthlyFee-ből
/// (lásd Services/PlanPricing.cs) — nincs külön eltárolva.
/// </summary>
public class SubscriptionPlan
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = "";

    /// <summary>Havidíj forintban.</summary>
    public int MonthlyFee { get; set; }

    /// <summary>Jutalék a foglalások árbevételéből, százalékban (pl. 1,5).</summary>
    public decimal CommissionPercent { get; set; }

    public PlanKind Kind { get; set; }

    public int SortOrder { get; set; }

    [MaxLength(400)]
    public string? Description { get; set; }

    // Stripe-ban létrehozott (idempotensen, induláskor) áranként a Price ID — csak Paid csomagnál.
    [MaxLength(80)]
    public string? StripePriceIdMonthly { get; set; }

    [MaxLength(80)]
    public string? StripePriceIdHalfYear { get; set; }

    [MaxLength(80)]
    public string? StripePriceIdYearly { get; set; }
}
