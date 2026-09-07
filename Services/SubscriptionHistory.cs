using foglalas.Models;

namespace foglalas.Services;

/// <summary>
/// Visszamenőleges előfizetés-feloldás. A jutalék mértéke NEM a partner mai csomagjától függ,
/// hanem attól, amelyik a foglalás keletkezésekor élt — 3% és 1,5% között nagy a különbség,
/// és a partner azóta válthatott. A Subscription sorok csomagváltáskor nem törlődnek (a régi
/// Cancelled lesz, új sor nyílik), ezért a történet ebből pontosan visszaolvasható.
///
/// Ez a projekt nem hoz létre foglalást (azokat a publikus foglalas app írja a közös
/// adatbázisba), ezért a foglalás soraiba nem tudunk pillanatképet menteni — az összerendelés
/// itt, olvasáskor történik.
/// </summary>
public static class SubscriptionHistory
{
    /// <summary>A "próbaidő alatt, még csomag nélkül" esetek megnevezése a kimutatásban.</summary>
    public const string TrialLabel = "Próbaidő (csomag nélkül)";

    /// <summary>
    /// Melyik előfizetés volt érvényben az adott pillanatban, vagy null, ha akkor még egyik sem
    /// (jellemzően a 30 napos próbaidő alatt leadott foglalásoknál).
    /// </summary>
    public static Subscription? At(IEnumerable<Subscription> partnerSubscriptions, DateTime atUtc) =>
        partnerSubscriptions
            .Where(s => s.StartedAtUtc <= atUtc && (s.CancelledAtUtc is null || s.CancelledAtUtc > atUtc))
            .OrderByDescending(s => s.StartedAtUtc)
            .FirstOrDefault();

    /// <summary>A pillanatban érvényes csomag neve és jutalékszázaléka (próbaidőnél 0%).</summary>
    public static (string PlanName, decimal CommissionPercent) PlanAt(IEnumerable<Subscription> partnerSubscriptions, DateTime atUtc)
    {
        var sub = At(partnerSubscriptions, atUtc);
        return sub?.Plan is null
            ? (TrialLabel, 0m)
            : (sub.Plan.Name, sub.Plan.CommissionPercent);
    }
}
