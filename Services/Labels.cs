using foglalas.Models;

namespace foglalas.Services;

/// <summary>Magyar megjelenítési nevek az enumokhoz (UI + emailek).</summary>
public static class Labels
{
    public static string Of(ApartmentType t) => t switch
    {
        ApartmentType.Apartman => "Apartman",
        ApartmentType.Fahaz => "Faház",
        ApartmentType.Nyaralo => "Nyaraló",
        ApartmentType.Panzio => "Panzió",
        ApartmentType.Vendeghaz => "Vendégház",
        ApartmentType.Apartmanhaz => "Apartmanház",
        ApartmentType.Szalloda => "Szálloda",
        _ => "Szállás"
    };

    public static string Of(PriceMode m) => m switch
    {
        PriceMode.PerPerson => "Ár / fő / éj",
        _ => "Ár / éj"
    };

    public static string Of(BookingStatus s) => s switch
    {
        BookingStatus.Pending => "Jóváhagyás alatt",
        BookingStatus.Confirmed => "Foglalt",
        BookingStatus.Rejected => "Elutasítva",
        BookingStatus.Cancelled => "Törölve",
        BookingStatus.AwaitingPayment => "Fizetésre vár",
        BookingStatus.PaymentExpired => "Fizetés elmaradt",
        _ => s.ToString()
    };

    public static string Of(EmailTemplateType t) => t switch
    {
        EmailTemplateType.BookingReceived => "Visszaigazolás (foglalás beérkezett)",
        EmailTemplateType.BookingConfirmed => "Sikeres foglalás (jóváhagyva)",
        EmailTemplateType.BookingRejected => "Elutasítás",
        EmailTemplateType.ReviewRequest => "Értékelés kérése",
        EmailTemplateType.BookingPaid => "Sikeres fizetés (kártyás foglalás)",
        EmailTemplateType.BookingCancelled => "Lemondás (visszatérítéssel)",
        EmailTemplateType.CleaningReminder => "Takarítási emlékeztető (takarítónak)",
        _ => t.ToString()
    };

    public static string Of(MealPlan m) => m switch
    {
        MealPlan.Breakfast => "Reggelivel",
        MealPlan.HalfBoard => "Félpanzióval",
        MealPlan.FullBoard => "Teljes ellátással",
        _ => "Ellátás nélkül"
    };

    public static string Of(SpaceType t) => t switch
    {
        SpaceType.Haloszoba => "Hálószoba",
        SpaceType.Nappali => "Nappali",
        SpaceType.Furdoszoba => "Fürdőszoba",
        SpaceType.Wc => "WC",
        SpaceType.Konyha => "Konyha",
        SpaceType.Etkezo => "Étkező",
        SpaceType.Terasz => "Terasz",
        SpaceType.Erkely => "Erkély",
        SpaceType.Gardrob => "Gardrób",
        SpaceType.Dolgozoszoba => "Dolgozószoba",
        SpaceType.Gyerekszoba => "Gyerekszoba",
        SpaceType.Mosokonyha => "Mosókonyha",
        SpaceType.Tarolo => "Tároló",
        _ => "Egyéb helyiség"
    };

    /// <summary>A kiválasztott étkezési lehetőségek felsorolása (flags).</summary>
    public static string Of(MealPlans meals)
    {
        if (meals == MealPlans.None) return "Nincs ellátás";
        var parts = new List<string>();
        if (meals.HasFlag(MealPlans.Breakfast)) parts.Add("Reggeli");
        if (meals.HasFlag(MealPlans.HalfBoard)) parts.Add("Félpanzió");
        if (meals.HasFlag(MealPlans.FullBoard)) parts.Add("Teljes ellátás");
        return string.Join(", ", parts);
    }

    /// <summary>A kiválasztott foglalási feltételek felsorolása (flags).</summary>
    public static string Of(BookingConditions c)
    {
        if (c == BookingConditions.None) return "Nincs megadva";
        var parts = new List<string>();
        if (c.HasFlag(BookingConditions.FreeCancellation)) parts.Add("Ingyenes lemondás");
        if (c.HasFlag(BookingConditions.FullRefund)) parts.Add("Teljes visszatérítés");
        if (c.HasFlag(BookingConditions.PartialRefund)) parts.Add("Részleges visszatérítés");
        if (c.HasFlag(BookingConditions.NonRefundable)) parts.Add("Nem visszatéríthető");
        if (c.HasFlag(BookingConditions.FlexibleRebooking)) parts.Add(FlexibleRebookingLabel);
        if (c.HasFlag(BookingConditions.InstantPayment)) parts.Add("Azonnali fizetés szükséges");
        if (c.HasFlag(BookingConditions.OnSitePayment)) parts.Add("Helyszíni fizetés");
        return string.Join(", ", parts);
    }

    /// <summary>Egyetlen étkezés-flag megnevezése (a vendégoldali kombó-sorokhoz).</summary>
    public static string MealFlag(int flag) => flag switch
    {
        (int)MealPlans.Breakfast => "Reggelivel",
        (int)MealPlans.HalfBoard => "Félpanzióval",
        (int)MealPlans.FullBoard => "Teljes ellátással",
        _ => "Ellátás nélkül"
    };

    /// <summary>A rugalmas átfoglalás megnevezése a vendégnek szóló megjegyzéssel.</summary>
    public const string FlexibleRebookingLabel = "Rugalmas átfoglalás (átfoglalás esetén egyeztessen a szállásfoglalóval)";

    /// <summary>Egyetlen feltétel-flag megnevezése (a vendégoldali kombó-sorokhoz).</summary>
    public static string ConditionFlag(int flag) => flag switch
    {
        (int)BookingConditions.FreeCancellation => "Ingyenes lemondás",
        (int)BookingConditions.FullRefund => "Teljes visszatérítés",
        (int)BookingConditions.PartialRefund => "Részleges visszatérítés",
        (int)BookingConditions.NonRefundable => "Nem visszatéríthető",
        (int)BookingConditions.FlexibleRebooking => FlexibleRebookingLabel,
        (int)BookingConditions.InstantPayment => "Azonnali fizetés szükséges",
        (int)BookingConditions.OnSitePayment => "Helyszíni fizetés",
        _ => "Feltétel"
    };

    public static string Of(Currency c) => c switch
    {
        Currency.EUR => "€",
        _ => "Ft"
    };

    /// <summary>Összeg formázása pénznem szerint: Ft egész számmal és ezres tagolással,
    /// EUR két tizedesjeggyel (ha van törtrész, egyébként egész számmal).</summary>
    public static string FormatMoney(decimal amount, Currency currency)
    {
        var hu = System.Globalization.CultureInfo.GetCultureInfo("hu-HU");
        return currency switch
        {
            Currency.EUR => (amount == Math.Round(amount) ? amount.ToString("N0", hu) : amount.ToString("N2", hu)) + " €",
            _ => Math.Round(amount).ToString("N0", hu) + " Ft"
        };
    }

    public static string Of(TouristTaxMode m) => m switch
    {
        TouristTaxMode.PercentOfPrice => "A szállásdíj százaléka",
        _ => "Ft / fő / éjszaka"
    };

    public static string Of(ChannelType c) => c switch
    {
        ChannelType.BookingCom => "Booking.com",
        ChannelType.Airbnb => "Airbnb",
        ChannelType.SzallasHu => "Szállás.hu",
        _ => "Egyéb csatorna"
    };

    public static string Of(BookingSource s) => s switch
    {
        BookingSource.Direct => "Saját foglalás",
        BookingSource.Manual => "Manuális foglalás",
        BookingSource.BookingCom => "Booking foglalás",
        BookingSource.Airbnb => "Airbnb foglalás",
        _ => "Egyéb foglalás"
    };

    /// <summary>Booking-szerű szöveges minősítés az 1–10-es átlagpontszámhoz.</summary>
    public static string RatingLabel(double avg) => avg switch
    {
        >= 9 => "Nagyszerű",
        >= 8 => "Kiváló",
        >= 7 => "Nagyon jó",
        >= 6 => "Jó",
        _ => "Megfelelő"
    };
}
