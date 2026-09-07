using foglalas.Models;

namespace foglalas.Services;

/// <summary>
/// Globális előfizetési-ciklus szabály (nem csomagonként tárolt): féléves fizetésnél
/// 1 hónapot, éves fizetésnél 2 hónapot enged el az árból.
/// </summary>
public static class PlanPricing
{
    public static int MonthsCovered(BillingCycle cycle) => cycle switch
    {
        BillingCycle.Monthly => 1,
        BillingCycle.HalfYear => 6,
        BillingCycle.Yearly => 12,
        _ => throw new ArgumentOutOfRangeException(nameof(cycle))
    };

    /// <summary>Hány havidíjnyi összeget kell ténylegesen fizetni (a kedvezmény már levonva).</summary>
    public static int BilledMonths(BillingCycle cycle) => cycle switch
    {
        BillingCycle.Monthly => 1,
        BillingCycle.HalfYear => 5,   // fél évre 1 hónap elengedve
        BillingCycle.Yearly => 10,    // 1 évre 2 hónap elengedve
        _ => throw new ArgumentOutOfRangeException(nameof(cycle))
    };

    /// <summary>A ciklus teljes ára forintban a csomag havidíjából számolva.</summary>
    public static int TotalPrice(SubscriptionPlan plan, BillingCycle cycle) =>
        plan.MonthlyFee * BilledMonths(cycle);

    public static string CycleLabel(BillingCycle cycle) => cycle switch
    {
        BillingCycle.Monthly => "Havi",
        BillingCycle.HalfYear => "Féléves",
        BillingCycle.Yearly => "Éves",
        _ => cycle.ToString()
    };
}
