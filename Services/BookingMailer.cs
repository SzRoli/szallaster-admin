using System.Net;
using foglalas.Data;
using foglalas.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace foglalas.Services;

/// <summary>
/// Foglalási emailek összeállítása és kiküldése. A partner saját sablonjait használja
/// (EmailTemplates tábla), ha nincs, a beépített alapértelmezést. A sablonokban
/// {{placeholder}} jelölők használhatók — a értékek HTML-kódolva kerülnek be.
/// </summary>
public class BookingMailer
{
    private readonly AppDbContext _db;
    private readonly IEmailSender _sender;
    private readonly AppOptions _app;
    private readonly CleaningService _cleaning;

    public BookingMailer(AppDbContext db, IEmailSender sender, IOptions<AppOptions> app, CleaningService cleaning)
    {
        _db = db;
        _sender = sender;
        _app = app.Value;
        _cleaning = cleaning;
    }

    /// <summary>A sablonokban használható jelölők (a szerkesztő felület is ezt listázza).</summary>
    public static readonly (string Token, string Description)[] Placeholders =
    [
        ("{{foglalasSzam}}", "A foglalás 6 jegyű egyedi azonosítója"),
        ("{{vendegNev}}", "A vendég teljes neve"),
        ("{{apartman}}", "Az apartman neve"),
        ("{{erkezes}}", "Érkezés dátuma"),
        ("{{tavozas}}", "Távozás dátuma"),
        ("{{ejszakak}}", "Éjszakák száma"),
        ("{{felnottek}}", "Felnőttek száma"),
        ("{{gyerekek}}", "Gyerekek száma"),
        ("{{ar}}", "Teljes ár"),
        ("{{erkezesiIdosav}}", "A vendég által megadott érkezési idősáv"),
        ("{{checkin}}", "Check-in időpont (ettől foglalható el)"),
        ("{{checkout}}", "Check-out időpont (eddig kell elhagyni)"),
        ("{{indoklas}}", "Elutasítás indoklása (csak elutasító emailben)"),
        ("{{partnerNev}}", "A szállásadó neve"),
        ("{{ntakSzam}}", "A szállás NTAK regisztrációs száma"),
        ("{{ertekelesLink}}", "Az egyedi értékelő-link (csak az értékelés-kérő emailben van értelme)"),
        ("{{takaritoNev}}", "A takarító neve (csak a takarítási emlékeztetőben)"),
        ("{{takaritasNap}}", "A takarítás napja (csak a takarítási emlékeztetőben)"),
        ("{{takaritasIdosav}}", "A takarítás idősávja, pl. 10:00–12:00 (csak a takarítási emlékeztetőben)"),
        ("{{takaritasHossz}}", "A takarítás hossza percben (csak a takarítási emlékeztetőben)"),
        ("{{szallasCim}}", "A szállás címe"),
        ("{{vendegSzam}}", "A vendégek száma (felnőtt + gyerek)"),
        ("{{takaritoNaptarLink}}", "A takarító saját, tokenes naptárának linkje (csak a takarítási emlékeztetőben)"),
        .. PaymentEmailValues.Placeholders,
    ];

    public async Task SendAsync(Booking booking, EmailTemplateType type, string? rejectReason = null)
    {
        var apartment = await LoadApartmentAsync(booking);
        var (subject, body, values) = await ComposeAsync(booking, apartment, type, rejectReason);

        await _sender.SendAsync(booking.Email, Render(subject, values), Render(body, values));
    }

    /// <summary>
    /// A takarítási emlékeztető — az EGYETLEN levél, ami nem a vendégnek megy, hanem a
    /// naptár-szabályban megadott takarító címére. Vendégadatot szándékosan nem tesz bele:
    /// a takarítónak az időpont, a cím és a saját naptár-linkje kell.
    /// </summary>
    public async Task SendCleaningReminderAsync(Booking booking, Apartment apartment, CleaningTask task, string toEmail)
    {
        var (subject, body, values) = await ComposeAsync(booking, apartment, EmailTemplateType.CleaningReminder, null, task);

        await _sender.SendAsync(toEmail, Render(subject, values), Render(body, values));
    }

    private async Task<Apartment> LoadApartmentAsync(Booking booking) =>
        booking.Apartment
            ?? await _db.Apartments.Include(a => a.AvailabilityRule)
                .Include(a => a.Property).ThenInclude(p => p!.HostUnit)
                .FirstAsync(a => a.Id == booking.ApartmentId);

    /// <summary>A tárgy, a törzs és a behelyettesítendő értékek — a partner saját sablonja,
    /// ha van, különben a beépített alapértelmezés.</summary>
    private async Task<(string Subject, string Body, Dictionary<string, string> Values)> ComposeAsync(
        Booking booking, Apartment apartment, EmailTemplateType type, string? rejectReason, CleaningTask? task = null)
    {
        var workspace = booking.Workspace
            ?? await _db.Workspaces.FirstAsync(w => w.Id == booking.WorkspaceId);

        var custom = await _db.EmailTemplates
            .FirstOrDefaultAsync(t => t.WorkspaceId == booking.WorkspaceId && t.Type == type);

        var (subject, body) = custom is not null
            ? (custom.Subject, custom.HtmlBody)
            : DefaultTemplate(type);

        var values = new Dictionary<string, string>
        {
            ["foglalasSzam"] = booking.BookingNumber ?? "-",
            ["vendegNev"] = $"{booking.LastName} {booking.FirstName}",
            ["apartman"] = apartment.Name,
            ["erkezes"] = booking.StartDate.ToString("yyyy. MM. dd."),
            ["tavozas"] = booking.EndDate.ToString("yyyy. MM. dd."),
            ["ejszakak"] = (booking.EndDate.DayNumber - booking.StartDate.DayNumber).ToString(),
            ["felnottek"] = booking.Adults.ToString(),
            ["gyerekek"] = booking.Children.ToString(),
            ["ar"] = Labels.FormatMoney(booking.TotalPrice, apartment.Property?.Currency ?? Currency.HUF),
            ["erkezesiIdosav"] = booking.ArrivalWindow ?? "-",
            ["checkin"] = BookingEngine.EffectiveCheckIn(apartment).ToString("HH:mm"),
            ["checkout"] = BookingEngine.EffectiveCheckOut(apartment).ToString("HH:mm"),
            ["indoklas"] = rejectReason ?? booking.RejectReason ?? "",
            ["partnerNev"] = workspace.Name,
            ["ntakSzam"] = apartment.Property?.HostUnit?.NtakRegNumber ?? "-",
            ["ertekelesLink"] = booking.ReviewToken is string token
                ? $"{_app.BaseUrl}/s/{booking.WorkspaceId}/ertekeles/{token}"
                : "",
            ["takaritoNev"] = apartment.Property?.CleanerName ?? "",
            ["takaritasNap"] = task is null ? "" : task.Start.ToString("yyyy. MM. dd."),
            ["takaritasIdosav"] = task?.TimeRange ?? "",
            ["takaritasHossz"] = task is null ? "" : booking.CleaningMinutes.ToString(),
            ["szallasCim"] = CleaningService.FormatAddress(apartment) ?? "",
            ["vendegSzam"] = (booking.Adults + booking.Children).ToString(),
            ["takaritoNaptarLink"] = _cleaning.BoardUrl(apartment.CleanerToken),
        };
        PaymentEmailValues.Add(values, booking, apartment.Property?.Currency ?? Currency.HUF, _app.BaseUrl);

        return (subject, body, values);
    }

    /// <summary>
    /// Minta-értékek a sablon-szerkesztő előnézetéhez és a teszt emailhez. Ugyanazokat a
    /// kulcsokat adja, mint az éles küldés, hogy az előnézet valósághű legyen.
    /// </summary>
    public static Dictionary<string, string> SampleValues(EmailTemplateType type, string? partnerName = null)
    {
        var values = BaseSampleValues(type, partnerName);
        PaymentEmailValues.AddSamples(values);
        return values;
    }

    private static Dictionary<string, string> BaseSampleValues(EmailTemplateType type, string? partnerName) => new()
    {
        ["foglalasSzam"] = "482913",
        ["vendegNev"] = "Minta Márton",
        ["apartman"] = "Levendula apartman",
        ["erkezes"] = "2026. 08. 10.",
        ["tavozas"] = "2026. 08. 14.",
        ["ejszakak"] = "4",
        ["felnottek"] = "2",
        ["gyerekek"] = "1",
        ["ar"] = "120 000 Ft",
        ["erkezesiIdosav"] = "14:00-15:00",
        ["checkin"] = "14:00",
        ["checkout"] = "10:00",
        ["indoklas"] = type == EmailTemplateType.BookingRejected
            ? "A megadott időszakban karbantartás lesz."
            : "",
        ["partnerNev"] = string.IsNullOrWhiteSpace(partnerName) ? "Példa Panzió" : partnerName,
        ["ntakSzam"] = "MA12345678",
        ["ertekelesLink"] = "https://szallaster.hu/s/1/ertekeles/minta-token",
        ["takaritoNev"] = "Takarító Tímea",
        ["takaritasNap"] = "2026. 08. 14.",
        ["takaritasIdosav"] = "11:00–13:00",
        ["takaritasHossz"] = "120",
        ["szallasCim"] = "8230 Balatonfüred, Kossuth utca 12.",
        ["vendegSzam"] = "3",
        ["takaritoNaptarLink"] = "https://admin.szallaster.hu/takaritas/minta-token",
    };

    /// <summary>A jelölők behelyettesítése — az előnézet és a teszt email is ezt használja,
    /// hogy pontosan azt lássa a partner, ami a vendégnek is kimenne.</summary>
    public static string Render(string template, Dictionary<string, string> values)
    {
        foreach (var (key, value) in values)
        {
            template = template.Replace("{{" + key + "}}", WebUtility.HtmlEncode(value));
        }
        return template;
    }

    /// <summary>Beépített alap-sablonok — a partner ezekből kiindulva szerkeszthet sajátot.</summary>
    public static (string Subject, string HtmlBody) DefaultTemplate(EmailTemplateType type) =>
        PaymentEmailValues.DefaultTemplate(type) ?? BuiltInTemplate(type);

    private static (string Subject, string HtmlBody) BuiltInTemplate(EmailTemplateType type) => type switch
    {
        EmailTemplateType.BookingReceived => (
            "Foglalásod beérkezett – {{apartman}}",
            """
            <h2>Kedves {{vendegNev}}!</h2>
            <p>Köszönjük a foglalásodat! A kérésed <strong>beérkezett, és jóváhagyásra vár</strong>.
            Amint a szállásadó jóváhagyja, újabb emailben értesítünk.</p>
            <h3>A foglalás részletei</h3>
            <ul>
              <li>Foglalási azonosító: <strong>{{foglalasSzam}}</strong></li>
              <li>Szállás: <strong>{{apartman}}</strong></li>
              <li>Érkezés: <strong>{{erkezes}}</strong> (check-in {{checkin}}-tól)</li>
              <li>Távozás: <strong>{{tavozas}}</strong> (check-out {{checkout}}-ig)</li>
              <li>Éjszakák: {{ejszakak}}</li>
              <li>Vendégek: {{felnottek}} felnőtt, {{gyerekek}} gyerek</li>
              <li>Érkezési idősáv: {{erkezesiIdosav}}</li>
              <li>Teljes ár: <strong>{{ar}}</strong></li>
            </ul>
            <p>Üdvözlettel,<br>{{partnerNev}}</p>
            <p style="color:#888;font-size:12px;">NTAK regisztrációs szám: {{ntakSzam}}</p>
            """),

        EmailTemplateType.BookingConfirmed => (
            "Sikeres foglalás – {{apartman}}",
            """
            <h2>Kedves {{vendegNev}}!</h2>
            <p>Örömmel értesítünk, hogy a foglalásodat a szállásadó <strong>jóváhagyta</strong>. Várunk szeretettel!</p>
            <h3>A foglalás részletei</h3>
            <ul>
              <li>Foglalási azonosító: <strong>{{foglalasSzam}}</strong></li>
              <li>Szállás: <strong>{{apartman}}</strong></li>
              <li>Érkezés: <strong>{{erkezes}}</strong> (check-in {{checkin}}-tól)</li>
              <li>Távozás: <strong>{{tavozas}}</strong> (check-out {{checkout}}-ig)</li>
              <li>Éjszakák: {{ejszakak}}</li>
              <li>Vendégek: {{felnottek}} felnőtt, {{gyerekek}} gyerek</li>
              <li>Teljes ár: <strong>{{ar}}</strong></li>
            </ul>
            <p>Üdvözlettel,<br>{{partnerNev}}</p>
            <p style="color:#888;font-size:12px;">NTAK regisztrációs szám: {{ntakSzam}}</p>
            """),

        EmailTemplateType.BookingRejected => (
            "Foglalásodat nem tudtuk elfogadni – {{apartman}}",
            """
            <h2>Kedves {{vendegNev}}!</h2>
            <p>Sajnálattal értesítünk, hogy a(z) <strong>{{apartman}}</strong> szállásra leadott
            (azonosító: <strong>{{foglalasSzam}}</strong>),
            <strong>{{erkezes}} – {{tavozas}}</strong> időszakra szóló foglalásodat a szállásadó nem tudta elfogadni.</p>
            <p><strong>Indoklás:</strong> {{indoklas}}</p>
            <p>Kérjük, nézz körül másik időpontban — szeretettel várunk máskor!</p>
            <p>Üdvözlettel,<br>{{partnerNev}}</p>
            """),

        EmailTemplateType.ReviewRequest => (
            "Milyen volt a tartózkodásod? – {{apartman}}",
            """
            <h2>Kedves {{vendegNev}}!</h2>
            <p>Reméljük, jól érezted magad a(z) <strong>{{apartman}}</strong> szálláson
            ({{erkezes}} – {{tavozas}}). Ha van két perced, örülnénk, ha megosztanád a véleményedet —
            ez másoknak is sokat segít a döntésben.</p>
            <p><a href="{{ertekelesLink}}" style="display:inline-block;padding:10px 20px;background:#1a7f5a;color:#fff;text-decoration:none;border-radius:6px;">Értékelés írása</a></p>
            <p>Üdvözlettel,<br>{{partnerNev}}</p>
            """),

        EmailTemplateType.CleaningReminder => (
            "Takarítás – {{apartman}}, {{takaritasNap}} {{takaritasIdosav}}",
            """
            <h2>Szia {{takaritoNev}}!</h2>
            <p>Emlékeztető: hamarosan takarítás következik a(z) <strong>{{apartman}}</strong> szálláson.</p>
            <ul>
              <li>Mikor: <strong>{{takaritasNap}} {{takaritasIdosav}}</strong> ({{takaritasHossz}} perc)</li>
              <li>Hol: {{szallasCim}}</li>
              <li>Vendégek száma: {{vendegSzam}}</li>
            </ul>
            <p>Az összes időpontodat itt látod — ezt a linket bármikor megnyithatod, bejelentkezés nem kell:</p>
            <p><a href="{{takaritoNaptarLink}}" style="display:inline-block;padding:10px 20px;background:#1a7f5a;color:#fff;text-decoration:none;border-radius:6px;">Takarítási naptár</a></p>
            <p>Köszönjük,<br>{{partnerNev}}</p>
            """),

        _ => ("Foglalás", "<p>{{vendegNev}}</p>")
    };
}
