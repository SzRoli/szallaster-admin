using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>A szálláshely foglalási módja — a partner a varázsló Feltételek lépésén állítja.</summary>
public enum BookingMode
{
    /// <summary>Csak jóváhagyásos (a mostani működés): a vendég leadja, a partner jóváhagyja.</summary>
    ApprovalOnly = 0,

    /// <summary>Csak kártyás fizetéssel foglalható: 50% foglaló vagy a teljes összeg.</summary>
    PaymentOnly = 1,

    /// <summary>A vendég választ: jóváhagyás kérése, 50% foglaló vagy teljes összeg.</summary>
    Both = 2
}

/// <summary>Amit a vendég a foglalás véglegesítésekor választott.</summary>
public enum PaymentChoice
{
    /// <summary>Jóváhagyást kér — nincs online fizetés.</summary>
    Approval = 0,

    /// <summary>A szállásdíj 50%-át fizeti ki kártyával.</summary>
    Deposit = 1,

    /// <summary>A teljes szállásdíjat kifizeti kártyával.</summary>
    Full = 2
}

public enum BookingPaymentProvider
{
    Stripe = 0,
    SimplePay = 1
}

public enum PaymentStatus
{
    /// <summary>A fizetési oldal létrejött, a vendég még nem fizetett.</summary>
    Created = 0,

    Paid = 1,

    /// <summary>Lejárt vagy megszakított fizetés — pénz nem mozdult.</summary>
    Expired = 2,

    Refunded = 3,
    PartiallyRefunded = 4
}

/// <summary>
/// Egy online fizetés (egy Checkout Session) a foglaláshoz. Csoportos (több szobás) foglalásnál
/// egyetlen fizetés fedi le az összes sort — ilyenkor a BookingGroupId köti össze őket, a
/// BookingId az első sorra mutat. Szolgáltató-független, hogy a SimplePay is ide kerülhessen.
/// </summary>
public class BookingPayment
{
    public int Id { get; set; }

    public int WorkspaceId { get; set; }

    public int BookingId { get; set; }
    public Booking? Booking { get; set; }

    public Guid? BookingGroupId { get; set; }

    public BookingPaymentProvider Provider { get; set; } = BookingPaymentProvider.Stripe;

    /// <summary>Stripe-nál a Checkout Session azonosítója (cs_...).</summary>
    [MaxLength(200)]
    public string? ProviderSessionId { get; set; }

    /// <summary>Stripe-nál a PaymentIntent azonosítója (pi_...) — a visszatérítés erre megy.</summary>
    [MaxLength(200)]
    public string? ProviderPaymentId { get; set; }

    /// <summary>A partner Stripe-fiókja, amelyre a fizetés utalódott (acct_...).</summary>
    [MaxLength(64)]
    public string? DestinationAccountId { get; set; }

    public decimal Amount { get; set; }
    public decimal RefundedAmount { get; set; }
    public Currency Currency { get; set; } = Currency.HUF;

    public PaymentStatus Status { get; set; } = PaymentStatus.Created;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAtUtc { get; set; }
}
