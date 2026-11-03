using foglalas.Data;
using foglalas.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;

namespace foglalas.Services;

/// <summary>
/// A partner Stripe-fiókjának összekötése (Stripe Connect, Accounts v2) és a kártyás
/// foglalások visszatérítése az adminból. A fiók „Managed Risk” beállítású: a csalási és
/// hitelkockázatot, valamint a be nem hajtható negatív egyenleget a Stripe viseli, a
/// Stripe-díjat a partner fizeti. Ezért a vendég fizetése közvetlenül a partner fiókján fut
/// (direct charge — Stripe-Account fejléccel), nem a platformon keresztül.
/// </summary>
public class StripeConnectService
{
    private readonly AppDbContext _db;
    private readonly StripeOptions _stripe;

    public StripeConnectService(AppDbContext db, IOptions<StripeOptions> stripe)
    {
        _db = db;
        _stripe = stripe.Value;
    }

    public bool IsConfigured => _stripe.IsConfigured;

    private Stripe.V2.CoreService V2Core => new StripeClient(_stripe.SecretKey).V2.Core;

    /// <summary>
    /// A Stripe regisztrációs (onboarding) oldal címe. Ha még nincs fiók, előbb létrehozunk
    /// egyet; a link egyszer használható és hamar lejár, ezért mindig frissen kérjük.
    /// </summary>
    public async Task<string> OnboardingUrlAsync(Workspace workspace, string? email, string adminBaseUrl)
    {
        if (string.IsNullOrWhiteSpace(workspace.StripeAccountId))
        {
            var account = await V2Core.Accounts.CreateAsync(new Stripe.V2.Core.AccountCreateOptions
            {
                ContactEmail = email,
                DisplayName = workspace.Name,
                // A partner a teljes Stripe-felületet kapja (dashboard.stripe.com): ott látja az
                // egyenlegét, a kifizetéseket, és ott kezeli a vitatott terheléseket is.
                Dashboard = "full",
                Identity = new Stripe.V2.Core.AccountCreateIdentityOptions { Country = "HU" },
                Defaults = new Stripe.V2.Core.AccountCreateDefaultsOptions
                {
                    Responsibilities = new Stripe.V2.Core.AccountCreateDefaultsResponsibilitiesOptions
                    {
                        FeesCollector = "stripe",
                        LossesCollector = "stripe"
                    }
                },
                Configuration = new Stripe.V2.Core.AccountCreateConfigurationOptions
                {
                    Merchant = new Stripe.V2.Core.AccountCreateConfigurationMerchantOptions
                    {
                        Mcc = "7011", // Szálláshely-szolgáltatás (hotels, motels, resorts).
                        Capabilities = new Stripe.V2.Core.AccountCreateConfigurationMerchantCapabilitiesOptions
                        {
                            CardPayments = new Stripe.V2.Core.AccountCreateConfigurationMerchantCapabilitiesCardPaymentsOptions { Requested = true }
                        }
                    }
                },
                Metadata = new Dictionary<string, string> { ["workspaceId"] = workspace.Id.ToString() }
            });
            workspace.StripeAccountId = account.Id;
            await _db.SaveChangesAsync();
        }

        var link = await V2Core.AccountLinks.CreateAsync(new Stripe.V2.Core.AccountLinkCreateOptions
        {
            Account = workspace.StripeAccountId,
            UseCase = new Stripe.V2.Core.AccountLinkCreateUseCaseOptions
            {
                Type = "account_onboarding",
                AccountOnboarding = new Stripe.V2.Core.AccountLinkCreateUseCaseAccountOnboardingOptions
                {
                    Configurations = new List<string> { "merchant" },
                    RefreshUrl = $"{adminBaseUrl}/Settings/StripeOnboarding",
                    ReturnUrl = $"{adminBaseUrl}/Settings/StripeReturn"
                }
            }
        });
        return link.Url;
    }

    /// <summary>
    /// A fiók állapotának frissítése a Stripe-tól: fogadhat-e már kártyás fizetést (a
    /// merchant konfiguráció card_payments képessége „active”). A Beállítások oldal és a
    /// varázsló betöltésekor is meghívjuk, amíg nem aktív — így webhook nélkül is frissül.
    /// </summary>
    public async Task RefreshAsync(Workspace workspace)
    {
        if (string.IsNullOrWhiteSpace(workspace.StripeAccountId) || !IsConfigured) return;
        var account = await V2Core.Accounts.GetAsync(workspace.StripeAccountId, new Stripe.V2.Core.AccountGetOptions
        {
            Include = new List<string> { "configuration.merchant", "requirements" }
        });
        var status = account.Configuration?.Merchant?.Capabilities?.CardPayments?.Status;
        workspace.StripeChargesEnabled = status == "active";
        workspace.StripeDetailsSubmitted = status is "active" or "pending";
        await _db.SaveChangesAsync();
    }

    /// <summary>A v1 account.updated esemény alkalmazása (ha a Stripe ilyet is küld a fiókról).</summary>
    public static void Apply(Workspace workspace, Account account)
    {
        workspace.StripeChargesEnabled = account.ChargesEnabled;
        workspace.StripeDetailsSubmitted = account.DetailsSubmitted;
    }

    /// <summary>A partner teljes Stripe-felülete — a saját Stripe-belépésével éri el.</summary>
    public const string DashboardUrl = "https://dashboard.stripe.com/";

    /// <summary>A foglalási sorhoz tartozó sikeres online fizetés (csoportos foglalásnál a közös).</summary>
    public async Task<BookingPayment?> PaymentForAsync(Booking booking) =>
        await _db.BookingPayments
            .Where(p => (p.Status == PaymentStatus.Paid || p.Status == PaymentStatus.PartiallyRefunded)
                        && (p.BookingId == booking.Id
                            || (booking.BookingGroupId != null && p.BookingGroupId == booking.BookingGroupId)))
            .OrderByDescending(p => p.Id)
            .FirstOrDefaultAsync();

    /// <summary>
    /// Visszatérítés a vendégnek a partner fiókjáról (a fizetés ott futott — direct charge).
    /// A ténylegesen visszautalt összeget adja vissza (a fizetés maradékáig).
    /// </summary>
    public async Task<decimal> RefundAsync(BookingPayment payment, decimal amount, string reason)
    {
        amount = Math.Min(amount, payment.Amount - payment.RefundedAmount);
        if (amount <= 0) return 0;

        await new RefundService().CreateAsync(new RefundCreateOptions
        {
            PaymentIntent = payment.ProviderPaymentId,
            Amount = OnlinePayment.ToStripeAmount(amount, payment.Currency),
            Metadata = new Dictionary<string, string> { ["reason"] = reason, ["bookingId"] = payment.BookingId.ToString() }
        }, new RequestOptions
        {
            StripeAccount = payment.DestinationAccountId,
            IdempotencyKey = $"booking-refund-{payment.Id}-{payment.RefundedAmount}-{amount}"
        });

        payment.RefundedAmount += amount;
        payment.Status = payment.RefundedAmount >= payment.Amount ? PaymentStatus.Refunded : PaymentStatus.PartiallyRefunded;
        await _db.SaveChangesAsync();
        return amount;
    }
}
