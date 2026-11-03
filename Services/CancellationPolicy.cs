using System.Globalization;
using System.Text.Json;
using foglalas.Models;

namespace foglalas.Services;

/// <summary>Egy lemondási sáv: ha a vendég legalább DaysBefore nappal az érkezés előtt mondja le,
/// a teljes foglalási érték (IFA nélkül) FeePercent %-a a lemondási díj.</summary>
public sealed class CancellationTier
{
    public int DaysBefore { get; set; }
    public decimal FeePercent { get; set; }
}

/// <summary>Egy lemondás eredménye: a díj (legfeljebb a befizetett összeg) és ami visszajár.</summary>
public readonly record struct CancellationQuote(decimal FeePercent, decimal Fee, decimal Refund);

/// <summary>
/// Lemondási szabályok: a partner a „Teljes visszatérítés” és a „Részleges visszatérítés”
/// feltételhez sávokat ad meg (pl. 14 nap: 0%, 7 nap: 50%, 0 nap: 100%), a „Nem
/// visszatéríthető” mindig 100%. A díj a teljes foglalási érték %-a, és a visszajáró összeg
/// = max(0, befizetett − díj) — díjtartozás nem keletkezik.
/// </summary>
public static class CancellationPolicy
{
    private const int FullRefund = (int)BookingConditions.FullRefund;
    private const int PartialRefund = (int)BookingConditions.PartialRefund;

    /// <summary>A szerkeszthető sávos feltételek.</summary>
    public static readonly int[] EditableFlags = { FullRefund, PartialRefund };

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly TimeZoneInfo Budapest = FindBudapest();

    private static TimeZoneInfo FindBudapest()
    {
        foreach (var id in new[] { "Europe/Budapest", "Central Europe Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.Local;
    }

    /// <summary>A mai nap budapesti idő szerint — a napokat ehhez mérjük.</summary>
    public static DateOnly Today() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Budapest));

    public static List<CancellationTier> NonRefundable() => new() { new() { DaysBefore = 0, FeePercent = 100 } };

    /// <summary>A sablon-sávok, amíg a partner nem írja át őket.</summary>
    public static List<CancellationTier> DefaultFor(int flag) => flag switch
    {
        FullRefund => new()
        {
            new() { DaysBefore = 14, FeePercent = 0 },
            new() { DaysBefore = 7, FeePercent = 50 },
            new() { DaysBefore = 0, FeePercent = 100 }
        },
        PartialRefund => new()
        {
            new() { DaysBefore = 30, FeePercent = 20 },
            new() { DaysBefore = 7, FeePercent = 50 },
            new() { DaysBefore = 0, FeePercent = 100 }
        },
        _ => NonRefundable()
    };

    /// <summary>Rendezés (távolabbi határidő elöl), korlátok, és kötelező „0 nap” sor.</summary>
    public static List<CancellationTier> Normalize(IEnumerable<CancellationTier>? tiers)
    {
        var list = (tiers ?? Enumerable.Empty<CancellationTier>())
            .Where(t => t is not null)
            .Select(t => new CancellationTier
            {
                DaysBefore = Math.Clamp(t.DaysBefore, 0, 365),
                FeePercent = Math.Clamp(Math.Round(t.FeePercent, 0), 0, 100)
            })
            .GroupBy(t => t.DaysBefore)
            .Select(g => g.First())
            .OrderByDescending(t => t.DaysBefore)
            .ToList();
        if (list.Count == 0 || list[^1].DaysBefore != 0)
            list.Add(new CancellationTier { DaysBefore = 0, FeePercent = 100 });
        return list;
    }

    /// <summary>Hibaüzenet, ha a díj az érkezéshez közeledve csökkenne; különben null.</summary>
    public static string? Validate(IReadOnlyList<CancellationTier> normalized)
    {
        for (var i = 1; i < normalized.Count; i++)
        {
            if (normalized[i].FeePercent < normalized[i - 1].FeePercent)
                return "A lemondási díj az érkezéshez közeledve nem csökkenhet.";
        }
        return null;
    }

    public static List<CancellationTier> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return NonRefundable();
        try
        {
            return Normalize(JsonSerializer.Deserialize<List<CancellationTier>>(json, JsonOptions));
        }
        catch (JsonException)
        {
            return NonRefundable();
        }
    }

    public static string Serialize(IEnumerable<CancellationTier> tiers) =>
        JsonSerializer.Serialize(Normalize(tiers), JsonOptions);

    /// <summary>A szálláshely sávjai feltételenként (flag → sávok); a hiányzó feltételhez a sablon.</summary>
    public static Dictionary<int, List<CancellationTier>> ParseMap(string? json)
    {
        Dictionary<int, List<CancellationTier>>? raw = null;
        if (!string.IsNullOrWhiteSpace(json))
        {
            try { raw = JsonSerializer.Deserialize<Dictionary<int, List<CancellationTier>>>(json, JsonOptions); }
            catch (JsonException) { raw = null; }
        }
        return EditableFlags.ToDictionary(f => f,
            f => raw is not null && raw.TryGetValue(f, out var t) && t is { Count: > 0 } ? Normalize(t) : DefaultFor(f));
    }

    public static string SerializeMap(IReadOnlyDictionary<int, List<CancellationTier>> map) =>
        JsonSerializer.Serialize(EditableFlags.ToDictionary(f => f,
            f => map.TryGetValue(f, out var t) ? Normalize(t) : DefaultFor(f)), JsonOptions);

    /// <summary>
    /// A foglalásra rámásolandó sávok a vendég választott feltételei szerint. Ha több
    /// visszatérítési feltétel is van a kombóban, a vendégnek kedvezőbb érvényes.
    /// </summary>
    public static List<CancellationTier> ForBooking(Property? property, BookingConditions conditions, RoomOffer? offer)
    {
        var map = ParseMap(property?.CancellationTiersJson);
        if (conditions.HasFlag(BookingConditions.FullRefund)) return map[FullRefund];
        if (conditions.HasFlag(BookingConditions.PartialRefund)) return map[PartialRefund];
        if (!conditions.HasFlag(BookingConditions.NonRefundable) && offer?.RefundableDaysBefore is int days)
            return Normalize(new[] { new CancellationTier { DaysBefore = days, FeePercent = 0 } });
        return NonRefundable();
    }

    /// <summary>A díj %-a, ha a vendég az érkezés előtt daysLeft nappal mond le.</summary>
    public static decimal FeePercentAt(IReadOnlyList<CancellationTier> tiers, int daysLeft)
    {
        foreach (var t in tiers.OrderByDescending(t => t.DaysBefore))
        {
            if (daysLeft >= t.DaysBefore) return t.FeePercent;
        }
        return 100;
    }

    /// <summary>Mennyi jár vissza, ha a vendég ma lemondja ezt a foglalási sort.</summary>
    public static CancellationQuote Quote(Booking booking, Currency currency, DateOnly today)
    {
        var tiers = Parse(booking.CancellationTiersJson);
        var percent = FeePercentAt(tiers, booking.StartDate.DayNumber - today.DayNumber);
        var paid = Math.Max(0, booking.PaidAmount - booking.RefundedAmount);
        var fee = Math.Min(paid, OnlinePayment.RoundMoney(booking.TotalPrice * percent / 100m, currency));
        return new CancellationQuote(percent, fee, paid - fee);
    }

    /// <summary>Olvasható összefoglaló a vendégnek, pl. „2026. 11. 17-ig ingyenes lemondás ·
    /// 2026. 11. 24-ig 50% lemondási díj · utána nem jár visszatérítés”.</summary>
    public static string Describe(IReadOnlyList<CancellationTier> tiers, DateOnly start, DateOnly? today = null)
    {
        var list = tiers.OrderByDescending(t => t.DaysBefore).ToList();
        if (list.All(t => t.FeePercent >= 100)) return "Nem visszatéríthető";
        if (list.All(t => t.FeePercent <= 0)) return "Ingyenes lemondás az érkezésig";

        static string Fee(decimal p) => p <= 0 ? "ingyenes lemondás" : $"{p:0}% lemondási díj";
        var parts = new List<string>();
        for (var i = 0; i < list.Count - 1; i++)
        {
            // Ez a sáv addig él, amíg még legalább DaysBefore nap van hátra.
            var until = start.AddDays(-list[i].DaysBefore);
            if (today is DateOnly t && until < t) continue;
            parts.Add($"{until.ToString("yyyy. MM. dd", CultureInfo.InvariantCulture)}-ig {Fee(list[i].FeePercent)}");
        }
        var last = list[^1].FeePercent;
        parts.Add(parts.Count == 0
            ? (last >= 100 ? "Nem visszatéríthető" : Fee(last))
            : "utána " + (last >= 100 ? "nem jár visszatérítés" : Fee(last)));
        var text = string.Join(" · ", parts);
        return char.ToUpper(text[0]) + text[1..];
    }
}

/// <summary>Az online fizetés közös számításai (összegek, Stripe-egységek, lejárat).</summary>
public static class OnlinePayment
{
    public const decimal DepositPercent = 50m;

    /// <summary>A Stripe Checkout lejárata — a Stripe legalább 30 percet követel, egy kis ráhagyással.</summary>
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(31);

    /// <summary>A szoba ennyivel a fizetési oldal lejárata után is foglalt marad, hogy a
    /// határidő utolsó pillanatában beérkező fizetésnek is legyen helye.</summary>
    public static readonly TimeSpan HoldGrace = TimeSpan.FromMinutes(5);

    public static bool AllowsApproval(BookingMode mode) => mode != BookingMode.PaymentOnly;
    public static bool AllowsPayment(BookingMode mode) => mode != BookingMode.ApprovalOnly;

    public static decimal RoundMoney(decimal amount, Currency currency) =>
        Math.Round(amount, currency == Currency.EUR ? 2 : 0, MidpointRounding.AwayFromZero);

    /// <summary>A kártyával fizetendő összeg egy foglalási sorra (az IFA a helyszínen fizetendő).</summary>
    public static decimal AmountDue(decimal totalPrice, PaymentChoice choice, Currency currency) => choice switch
    {
        PaymentChoice.Deposit => RoundMoney(totalPrice * DepositPercent / 100m, currency),
        PaymentChoice.Full => RoundMoney(totalPrice, currency),
        _ => 0
    };

    /// <summary>Stripe-egység: a HUF és az EUR is „kétdecimálisként” megy (×100); a forint
    /// egész összeg, így a Stripe HUF-ra vonatkozó, 100-zal oszthatósági szabálya teljesül.</summary>
    public static long ToStripeAmount(decimal amount, Currency currency) =>
        (long)Math.Round(RoundMoney(amount, currency) * 100m, MidpointRounding.AwayFromZero);

    public static string StripeCurrency(Currency currency) => currency == Currency.EUR ? "eur" : "huf";

    public static string Label(PaymentChoice choice) => choice switch
    {
        PaymentChoice.Deposit => "50% foglaló kártyával",
        PaymentChoice.Full => "Teljes összeg kártyával",
        _ => "Jóváhagyás kérése"
    };
}
