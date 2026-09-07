using foglalas.Data;
using foglalas.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Services;

/// <summary>Egy Partner próbaidő/előfizetés-állapota — a gate middleware és a UI ebből dönt.</summary>
public readonly record struct TrialStatus(bool InTrial, int DaysLeft, DateTime TrialEndsAtUtc);

/// <summary>
/// A Partner próbaidejét és aktív előfizetését adja vissza. 30 napos ingyenes próbaidő
/// a Partner.CreatedAtUtc-től számolva; utána csomagválasztás kötelező, ha még nincs
/// aktív (Status==Active) Subscription sora.
/// </summary>
public class SubscriptionService
{
    private const int TrialDays = 30;

    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _http;

    public SubscriptionService(AppDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    /// <summary>A layout állapot-jelvényéhez: a bejelentkezett partner próbaidő/előfizetés állapota.</summary>
    public async Task<(TrialStatus Trial, Subscription? Active)> GetStatusForCurrentPartnerAsync()
    {
        var partnerId = _http.HttpContext?.User.GetPartnerId();
        if (partnerId is null) return (default, null);

        var partner = await _db.Partners.AsNoTracking().FirstOrDefaultAsync(p => p.Id == partnerId.Value);
        if (partner is null) return (default, null);

        return (GetTrialStatus(partner), await GetActiveAsync(partnerId.Value));
    }

    public static TrialStatus GetTrialStatus(Partner partner)
    {
        var endsAtUtc = partner.CreatedAtUtc.AddDays(TrialDays);
        var daysLeft = (int)Math.Ceiling((endsAtUtc - DateTime.UtcNow).TotalDays);
        return new TrialStatus(daysLeft > 0, Math.Max(daysLeft, 0), endsAtUtc);
    }

    /// <summary>A Partner jelenleg érvényes előfizetése (legfrissebb Active VAGY Paused sor), vagy null.
    /// A Paused (admin-szüneteltetés) NEM zár ki — csak a Stripe-terhelés áll le közben.</summary>
    public async Task<Subscription?> GetActiveAsync(int partnerId) =>
        await _db.Subscriptions.AsNoTracking()
            .Include(s => s.Plan)
            .Where(s => s.PartnerId == partnerId && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Paused))
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync();

    /// <summary>Igaz, ha a próbaidő lejárt ÉS nincs aktív előfizetés — ekkor kötelező csomagot választani.</summary>
    public async Task<bool> RequiresPlanSelectionAsync(Partner partner)
    {
        if (GetTrialStatus(partner).InTrial) return false;
        return await GetActiveAsync(partner.Id) is null;
    }
}
