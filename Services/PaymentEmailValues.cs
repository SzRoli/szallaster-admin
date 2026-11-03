using foglalas.Models;

namespace foglalas.Services;

/// <summary>
/// Az online fizetéshez és lemondáshoz tartozó email-jelölők és alap-sablonok. Mindkét
/// projekt (admin és publikus oldal) ugyanezt használja, hogy a levelek egyformák legyenek.
/// </summary>
public static class PaymentEmailValues
{
    public static readonly (string Token, string Description)[] Placeholders =
    {
        ("{{fizetettOsszeg}}", "A kártyával kifizetett összeg (kártyás foglalásnál)"),
        ("{{fizetesModja}}", "Fizetés módja: 50% foglaló vagy teljes összeg"),
        ("{{fennmaradoOsszeg}}", "A még ki nem fizetett szállásdíj (50% foglalónál a másik fele; IFA nélkül)"),
        ("{{ifa}}", "Az idegenforgalmi adó összege (a helyszínen fizetendő)"),
        ("{{lemondasiFeltetel}}", "A foglalás lemondási feltételei dátumokkal"),
        ("{{lemondasLink}}", "A vendég lemondó linkje (csak a sikeres fizetés emailben)"),
        ("{{visszaterites}}", "A visszautalt összeg (csak a lemondás emailben)"),
    };

    public static void Add(Dictionary<string, string> values, Booking booking, Currency currency, string baseUrl)
    {
        values["fizetettOsszeg"] = Labels.FormatMoney(booking.PaidAmount, currency);
        values["fizetesModja"] = OnlinePayment.Label(booking.PaymentChoice);
        values["fennmaradoOsszeg"] = Labels.FormatMoney(Math.Max(0, booking.TotalPrice - booking.PaidAmount), currency);
        values["ifa"] = Labels.FormatMoney(booking.TouristTaxAmount, currency);
        values["lemondasiFeltetel"] = CancellationPolicy.Describe(
            CancellationPolicy.Parse(booking.CancellationTiersJson), booking.StartDate);
        values["lemondasLink"] = booking.CancelToken is string token
            ? $"{baseUrl.TrimEnd('/')}/s/{booking.WorkspaceId}/lemondas/{token}"
            : "";
        values["visszaterites"] = Labels.FormatMoney(booking.RefundedAmount, currency);
    }

    public static void AddSamples(Dictionary<string, string> values)
    {
        values["fizetettOsszeg"] = "60 000 Ft";
        values["fizetesModja"] = OnlinePayment.Label(PaymentChoice.Deposit);
        values["fennmaradoOsszeg"] = "60 000 Ft";
        values["ifa"] = "4 000 Ft";
        values["lemondasiFeltetel"] = "2026. 07. 27-ig ingyenes lemondás · 2026. 08. 03-ig 50% lemondási díj · utána nem jár visszatérítés";
        values["lemondasLink"] = "https://szallaster.hu/s/1/lemondas/minta-token";
        values["visszaterites"] = "60 000 Ft";
    }

    public static (string Subject, string HtmlBody)? DefaultTemplate(EmailTemplateType type) => type switch
    {
        EmailTemplateType.BookingPaid => (
            "Sikeres fizetés, a foglalásod visszaigazolva – {{apartman}}",
            """
            <h2>Kedves {{vendegNev}}!</h2>
            <p>Köszönjük, a fizetésed <strong>sikeres volt</strong>, a foglalásod <strong>visszaigazolva</strong>. Várunk szeretettel!</p>
            <h3>A foglalás részletei</h3>
            <ul>
              <li>Foglalási azonosító: <strong>{{foglalasSzam}}</strong></li>
              <li>Szállás: <strong>{{apartman}}</strong></li>
              <li>Érkezés: <strong>{{erkezes}}</strong> (check-in {{checkin}}-tól)</li>
              <li>Távozás: <strong>{{tavozas}}</strong> (check-out {{checkout}}-ig)</li>
              <li>Éjszakák: {{ejszakak}}</li>
              <li>Vendégek: {{felnottek}} felnőtt, {{gyerekek}} gyerek</li>
              <li>Szállásdíj: <strong>{{ar}}</strong></li>
              <li>Kifizetve kártyával: <strong>{{fizetettOsszeg}}</strong> ({{fizetesModja}})</li>
              <li>Fennmaradó szállásdíj: <strong>{{fennmaradoOsszeg}}</strong></li>
              <li>Idegenforgalmi adó (a helyszínen fizetendő): {{ifa}}</li>
            </ul>
            <h3>Lemondási feltételek</h3>
            <p>{{lemondasiFeltetel}}</p>
            <p>A lemondási díj a szállásdíj %-a, és legfeljebb a már kifizetett összeg lehet. Ha le szeretnéd mondani a foglalást, itt teheted meg:</p>
            <p><a href="{{lemondasLink}}" style="display:inline-block;padding:10px 20px;background:#888;color:#fff;text-decoration:none;border-radius:6px;">Foglalás lemondása</a></p>
            <p>Üdvözlettel,<br>{{partnerNev}}</p>
            <p style="color:#888;font-size:12px;">NTAK regisztrációs szám: {{ntakSzam}}</p>
            """),

        EmailTemplateType.BookingCancelled => (
            "Foglalásod lemondva – {{apartman}}",
            """
            <h2>Kedves {{vendegNev}}!</h2>
            <p>A(z) <strong>{{apartman}}</strong> szállásra szóló foglalásodat
            (azonosító: <strong>{{foglalasSzam}}</strong>, {{erkezes}} – {{tavozas}}) <strong>lemondtuk</strong>.</p>
            <ul>
              <li>Kifizetve: {{fizetettOsszeg}}</li>
              <li>Visszatérítés: <strong>{{visszaterites}}</strong></li>
            </ul>
            <p>A visszatérítés általában 5–10 munkanapon belül jelenik meg a kártyádon.</p>
            <p>Üdvözlettel,<br>{{partnerNev}}</p>
            """),

        _ => null
    };
}
