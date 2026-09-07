using System.Globalization;
using System.Text;
using Ical.Net.DataTypes;
// Alias: a saját névterünk (foglalas.Services.Ical) miatt a puszta "Ical.Net" hivatkozás
// befelé, a mi Ical névterünkbe keresne, a "Calendar" pedig ütközne a System.Globalization-nel.
using IcalCalendar = Ical.Net.Calendar;

namespace foglalas.Services.Ical;

/// <summary>Egy külső naptárból kiolvasott foglalt időszak (a nap-pontos része).</summary>
/// <param name="Uid">A csatorna esemény-azonosítója — ez alapján ismerjük fel újraszinkronnál.</param>
/// <param name="Start">Érkezés napja.</param>
/// <param name="End">Távozás napja (EXKLUZÍV — ez az éjszaka már nem foglalt), mint nálunk mindenhol.</param>
/// <param name="Summary">Az esemény szövege, ha a csatorna küldött ilyet (csak megjelenítésre).</param>
public record IcalEvent(string Uid, DateOnly Start, DateOnly End, string? Summary);

/// <summary>
/// iCalendar (RFC 5545) olvasás és írás.
///
/// Az olvasás SZÁNDÉKOSAN csatorna-független: a szabvány ugyanaz mindenhol, csak a
/// mezők kitöltése tér el (a Booking.com és a Szállás.hu csak UID/DTSTART/DTEND/SUMMARY
/// mezőt küld, az Airbnb DESCRIPTION-t is). Ezért csak a három lényegi mezőt használjuk,
/// és nem írunk platformonként külön feldolgozót — így minden iCal-kompatibilis oldal
/// (Booking.com, Szállás.hu, Airbnb, Vrbo...) ugyanazon az úton megy át.
///
/// A tényleges elemzést az Ical.Net végzi, nem saját string-darabolás: az kezeli a
/// hajtogatott (folded) sorokat, az escape-elést, az időzónás és a csak dátumot tartalmazó
/// (VALUE=DATE) formákat is — ezekben térnek el egymástól a szolgáltatók.
/// </summary>
public static class IcalFormat
{
    /// <summary>A saját exportunkban ez a gyártó-azonosító megy ki.</summary>
    private const string ProdId = "-//Szallaster//Foglalasi naptar//HU";

    // ---------- Olvasás ----------

    /// <summary>
    /// Kiolvassa a foglalt időszakokat egy .ics tartalomból. A lemondott (STATUS:CANCELLED)
    /// és a "szabad"-ként jelölt (TRANSP:TRANSPARENT) események kimaradnak, mert azok nem
    /// zárolnak naptárat. Hibás tartalomnál kivételt dob — a hívó azt írja a feed hibájába.
    /// </summary>
    public static List<IcalEvent> Parse(string ics)
    {
        var calendar = IcalCalendar.Load(ics);
        var result = new List<IcalEvent>();
        if (calendar is null) return result;

        foreach (var ev in calendar.Events)
        {
            if (string.Equals(ev.Status, "CANCELLED", StringComparison.OrdinalIgnoreCase)) continue;
            if (string.Equals(ev.Transparency, "TRANSPARENT", StringComparison.OrdinalIgnoreCase)) continue;

            var start = DateOf(ev.Start);
            if (start is null) continue;

            // DTEND nem kötelező. Ha hiányzik, egyetlen napról van szó (a szabvány szerint a
            // DURATION is szóba jön, azt az Ical.Net már beleszámolja az End-be).
            var end = DateOf(ev.End) ?? start.Value.AddDays(1);
            if (end <= start.Value) end = start.Value.AddDays(1);

            var uid = string.IsNullOrWhiteSpace(ev.Uid)
                // UID nélküli esemény ritka, de a szabvány szerint sem tilos üresen hagyni:
                // ilyenkor az időszakból képzünk állandó azonosítót, hogy a következő
                // szinkronnál ugyanazt az eseményt ismerjük fel benne.
                ? $"noref-{start.Value:yyyyMMdd}-{end:yyyyMMdd}"
                : ev.Uid.Trim();

            result.Add(new IcalEvent(Trim(uid, 300)!, start.Value, end, Trim(ev.Summary?.Trim(), 300)));
        }

        return result;
    }

    /// <summary>
    /// A CalDateTime nap-pontos része. A csatornák többsége VALUE=DATE-tel küld (nincs idő),
    /// de van, aki időzónás időbélyeget ad — nekünk mindkettőből a naptári nap kell.
    /// </summary>
    private static DateOnly? DateOf(CalDateTime? value) =>
        value is null ? null : DateOnly.FromDateTime(value.Value);

    private static string? Trim(string? s, int max) =>
        s is null || s.Length <= max ? s : s[..max];

    // ---------- Írás ----------

    /// <summary>
    /// A saját naptárunk .ics tartalma: a megadott (foglalt) időszakokból egy-egy egész napos
    /// VEVENT. A DTEND itt is exkluzív, tehát pont azt jelenti, amit nálunk a Booking.EndDate:
    /// a távozás napja már szabad.
    /// </summary>
    public static string Build(string calendarName, IEnumerable<(DateOnly Start, DateOnly End, string Uid, string Summary)> busy)
    {
        var sb = new StringBuilder();
        Line(sb, "BEGIN:VCALENDAR");
        Line(sb, "VERSION:2.0");
        Line(sb, "PRODID:" + ProdId);
        Line(sb, "CALSCALE:GREGORIAN");
        Line(sb, "METHOD:PUBLISH");
        Line(sb, "X-WR-CALNAME:" + Escape(calendarName));
        // A letöltő oldalak ebből tudják, milyen sűrűn érdemes újra lekérniük.
        Line(sb, "X-PUBLISHED-TTL:PT1H");
        Line(sb, "REFRESH-INTERVAL;VALUE=DURATION:PT1H");

        var stamp = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
        foreach (var (start, end, uid, summary) in busy)
        {
            Line(sb, "BEGIN:VEVENT");
            Line(sb, "UID:" + Escape(uid));
            Line(sb, "DTSTAMP:" + stamp);
            Line(sb, $"DTSTART;VALUE=DATE:{start:yyyyMMdd}");
            Line(sb, $"DTEND;VALUE=DATE:{end:yyyyMMdd}");
            Line(sb, "SUMMARY:" + Escape(summary));
            // Foglaltként kell számítani a fogadó oldalon (ez zárolja a naptárat).
            Line(sb, "TRANSP:OPAQUE");
            Line(sb, "END:VEVENT");
        }

        Line(sb, "END:VCALENDAR");
        return sb.ToString();
    }

    /// <summary>
    /// Egy sor a szabvány szerint: CRLF sorvég, és 75 oktetnél hosszabb sor "hajtogatva"
    /// (a folytatás egy szóközzel kezdődik). Több olvasó elhasal a túl hosszú sorokon.
    /// </summary>
    private static void Line(StringBuilder sb, string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        if (bytes.Length <= 75)
        {
            sb.Append(content).Append("\r\n");
            return;
        }

        // A hajtás nem eshet többbájtos karakter közepébe, ezért bájtokon lépkedünk,
        // és csak karakterhatáron vágunk.
        var chunk = new StringBuilder();
        var used = 0;
        var limit = 75;
        foreach (var ch in content)
        {
            var size = Encoding.UTF8.GetByteCount(ch.ToString());
            if (used + size > limit)
            {
                sb.Append(chunk).Append("\r\n ");
                chunk.Clear();
                used = 1;   // a folytatósor kezdő szóköze
                limit = 75;
            }
            chunk.Append(ch);
            used += size;
        }
        sb.Append(chunk).Append("\r\n");
    }

    /// <summary>Szövegmező escape-elése (RFC 5545): fordított perjel, pontosvessző, vessző, újsor.</summary>
    private static string Escape(string? text) => (text ?? string.Empty)
        .Replace("\\", "\\\\")
        .Replace(";", "\\;")
        .Replace(",", "\\,")
        .Replace("\r\n", "\\n")
        .Replace("\n", "\\n")
        .Replace("\r", "\\n");
}
