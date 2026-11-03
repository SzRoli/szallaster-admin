using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using foglalas.Data;
using foglalas.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace foglalas.Services.Ical;

/// <summary>Egy iCal cím szinkronjának eredménye (a felületre és a naplóba).</summary>
public record IcalSyncResult(bool Ok, int Events, string? Error);

/// <summary>
/// A naptár-szinkron két iránya EGY helyen:
///
/// KIFELÉ — minden foglalható egységnek van egy titkos tokenje (Apartment.IcalToken),
/// amiből a publikus /ical/{token}.ics cím áll. Ez a cím MAGÁTÓL létrejön (EnsureTokensAsync),
/// tehát új szoba felvétele után a partner azonnal másolhatja; nekünk semmit nem kell
/// publikálni vagy beállítani hozzá.
///
/// BEFELÉ — a partner beilleszti a csatornák (Booking.com, Szállás.hu, Airbnb...) .ics
/// címét (IcalFeed), a háttérfolyamat pedig 12 percenként letölti és az eseményekből
/// CalendarBlock zárolásokat készít.
///
/// Az export SZÁNDÉKOSAN csak azokat a napokat adja ki, amikor a szobatípusból EGY
/// szabad egység sincs. Az iCal nem ismeri a készlet fogalmát: egy esemény ott "zárva"
/// jelentésű. Ha egy 3 szobás típusból egy foglalt, azt kifelé nem szabad lezárásnak
/// mutatni. Ez egyben meg is fogja a visszhangot: amit kiadtunk, csak akkor jöhet vissza
/// tőlük zárásként, ha nálunk amúgy is tele van a nap.
/// </summary>
public class IcalService
{
    /// <summary>Ennyi napra visszamenőleg és ennyi évre előre adjuk ki a foglaltságot.</summary>
    private const int ExportPastDays = 30;
    private const int ExportFutureYears = 2;

    /// <summary>A letöltött naptár maximális mérete — védekezés a végtelen válasz ellen.</summary>
    private const int MaxFeedBytes = 5 * 1024 * 1024;

    private readonly AppDbContext _db;
    private readonly HttpClient _http;
    private readonly AppOptions _app;
    private readonly ILogger<IcalService> _logger;

    public IcalService(AppDbContext db, HttpClient http, IOptions<AppOptions> app, ILogger<IcalService> logger)
    {
        _db = db;
        _http = http;
        _app = app.Value;
        _logger = logger;
    }

    // ---------------- Export (kifelé) ----------------

    /// <summary>
    /// Gondoskodik róla, hogy minden átadott egységnek legyen iCal tokenje. A felületek
    /// megjelenítés ELŐTT ezt hívják, így a partnernek soha nem kell "engedélyeznie"
    /// semmit: ha most vett fel egy szobát, a link már ott van mellette.
    /// </summary>
    public async Task EnsureTokensAsync(IEnumerable<Apartment> apartments)
    {
        var missing = apartments.Where(a => string.IsNullOrWhiteSpace(a.IcalToken)).ToList();
        if (missing.Count == 0) return;

        foreach (var apartment in missing)
            apartment.IcalToken = NewToken();

        await _db.SaveChangesAsync();
    }

    /// <summary>Kriptográfiailag véletlen, 32 hexa karakteres token (kitalálhatatlan cím).</summary>
    private static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

    /// <summary>
    /// Az egység publikus iCal címe. Az alap-cím az App:AdminBaseUrl beállításból jön —
    /// a háttérfolyamatnak és a nézeteknek is ugyanaz kell, hogy a partner ugyanazt a
    /// linket lássa, amit a csatornák meghívnak.
    /// </summary>
    public string ExportUrl(string? token, HttpRequest? request = null)
    {
        if (string.IsNullOrWhiteSpace(token)) return string.Empty;

        var baseUrl = (string.IsNullOrWhiteSpace(_app.AdminBaseUrl)
                ? (request is null ? string.Empty : $"{request.Scheme}://{request.Host}")
                : _app.AdminBaseUrl)
            .TrimEnd('/');

        return $"{baseUrl}/ical/{token}.ics";
    }

    /// <summary>
    /// Az egység .ics tartalma: a teljesen foglalt napok összevont időszakonként.
    /// Foglaltnak számít a jóváhagyott ÉS a jóváhagyásra váró foglalás, a kézi zárolás,
    /// és a más csatornáról importált zárolás is — utóbbi adja a csatornák közti átjárást.
    /// </summary>
    public async Task<string> BuildExportAsync(Apartment apartment)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var from = today.AddDays(-ExportPastDays);
        var to = today.AddYears(ExportFutureYears);

        var busyDays = await BusyDaysAsync(apartment, from, to);

        var events = new List<(DateOnly Start, DateOnly End, string Uid, string Summary)>();
        foreach (var (start, end) in MergeRanges(busyDays))
        {
            // Az azonosító a tartományból képződik: ugyanaz a foglalt időszak minden
            // letöltésnél ugyanazt az UID-t kapja, így a fogadó oldal nem duplikálja.
            var uid = $"szallaster-{apartment.Id}-{start:yyyyMMdd}-{end:yyyyMMdd}@szallaster.hu";
            events.Add((start, end, uid, "Foglalt (Szállástér)"));
        }

        return IcalFormat.Build($"{apartment.Name} – foglaltság", events);
    }

    /// <summary>
    /// Azok a napok a [from, to) tartományból, amikor a szobatípusból egyetlen szabad
    /// egység sincs. A készletet (UnitCount) a foglalások Units mezője és a zárolások
    /// Units mezője fogyasztja; a kézi zárolás (Units = 0) a teljes készletet lezárja.
    /// </summary>
    private async Task<HashSet<DateOnly>> BusyDaysAsync(Apartment apartment, DateOnly from, DateOnly to)
    {
        var unitCount = Math.Max(1, apartment.UnitCount);

        var bookings = await _db.Bookings.AsNoTracking()
            .Where(b => b.ApartmentId == apartment.Id
                        && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed
                            || (b.Status == BookingStatus.AwaitingPayment && b.HoldExpiresAtUtc > DateTime.UtcNow))
                        && b.StartDate < to && from < b.EndDate)
            .Select(b => new { b.StartDate, b.EndDate, b.Units })
            .ToListAsync();

        var blocks = await _db.CalendarBlocks.AsNoTracking()
            .Where(x => x.ApartmentId == apartment.Id && x.StartDate < to && from < x.EndDate)
            .Select(x => new { x.StartDate, x.EndDate, x.Units })
            .ToListAsync();

        var busy = new HashSet<DateOnly>();
        for (var day = from; day < to; day = day.AddDays(1))
        {
            var taken = bookings.Where(b => b.StartDate <= day && day < b.EndDate).Sum(b => Math.Max(1, b.Units));

            var covering = blocks.Where(x => x.StartDate <= day && day < x.EndDate).ToList();
            if (covering.Any(x => x.Units <= 0)) { busy.Add(day); continue; }
            taken += covering.Sum(x => x.Units);

            if (taken >= unitCount) busy.Add(day);
        }

        return busy;
    }

    /// <summary>Egymást követő napokból összefüggő [kezdet, vég) időszakok.</summary>
    private static List<(DateOnly Start, DateOnly End)> MergeRanges(HashSet<DateOnly> days)
    {
        var ranges = new List<(DateOnly Start, DateOnly End)>();
        DateOnly? start = null;
        DateOnly? previous = null;

        foreach (var day in days.OrderBy(d => d))
        {
            if (start is null) { start = day; previous = day; continue; }
            if (day == previous!.Value.AddDays(1)) { previous = day; continue; }

            ranges.Add((start.Value, previous.Value.AddDays(1)));
            start = day;
            previous = day;
        }

        if (start is not null) ranges.Add((start.Value, previous!.Value.AddDays(1)));
        return ranges;
    }

    // ---------------- Import (befelé) ----------------

    /// <summary>
    /// Egy iCal cím letöltése és feldolgozása: a naptár eseményeiből zárolás lesz.
    /// Az eredményt (időpont, hibaüzenet, eseményszám) a feed sorába is beírjuk, hogy a
    /// partner és az admin felületen is látszódjon, mikor futott és mi történt.
    /// A hívó menti a változásokat (SaveChangesAsync) — így egy körben több feed is mehet.
    /// </summary>
    public async Task<IcalSyncResult> SyncFeedAsync(IcalFeed feed, CancellationToken ct = default)
    {
        feed.LastSyncAtUtc = DateTime.UtcNow;

        string ics;
        try
        {
            ics = await DownloadAsync(feed.Url, ct);
        }
        catch (Exception ex)
        {
            // A teljes kivétel-lánc a szerver naplójába megy; a felületre csak a rövid,
            // érthető változat kerül (feed.LastError).
            _logger.LogWarning(ex, "iCal letöltés sikertelen: feed #{FeedId}, cím {Url}", feed.Id, feed.Url);
            return Fail(feed, Describe(ex));
        }

        List<IcalEvent> events;
        try
        {
            events = IcalFormat.Parse(ics);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "iCal feldolgozási hiba: feed #{FeedId}", feed.Id);
            return Fail(feed, "A naptár tartalma nem értelmezhető (nem érvényes iCal).");
        }

        // A múltat nem tartjuk karban: a tegnapnál korábban véget ért eseménnyel már
        // semmi dolgunk, viszont a tábla feleslegesen hízna tőle.
        var cutoff = DateOnly.FromDateTime(DateTime.Today).AddDays(-1);
        var fresh = events
            .Where(e => e.End > cutoff)
            .GroupBy(e => e.Uid)
            .Select(g => g.First())
            .ToList();

        var existing = await _db.CalendarBlocks
            .Where(x => x.IcalFeedId == feed.Id)
            .ToListAsync(ct);

        var byUid = new Dictionary<string, CalendarBlock>(StringComparer.Ordinal);
        foreach (var block in existing)
            if (block.ExternalUid is not null) byUid.TryAdd(block.ExternalUid, block);

        foreach (var ev in fresh)
        {
            if (byUid.TryGetValue(ev.Uid, out var block))
            {
                // Átfoglalás/dátummódosítás a csatornán: a meglévő sort igazítjuk.
                block.StartDate = ev.Start;
                block.EndDate = ev.End;
                block.Note = NoteFor(feed, ev);
                continue;
            }

            _db.CalendarBlocks.Add(new CalendarBlock
            {
                WorkspaceId = feed.WorkspaceId,
                ApartmentId = feed.ApartmentId,
                StartDate = ev.Start,
                EndDate = ev.End,
                // Egy esemény a csatornán egy foglalás, tehát a készletből EGY egységet
                // fogyaszt — nem az egészet (azt csak a kézi zárolás teszi, Units = 0).
                Units = 1,
                IcalFeedId = feed.Id,
                ExternalUid = ev.Uid,
                Note = NoteFor(feed, ev)
            });
        }

        // Amit a csatorna már nem küld (lemondták, lejárt), az nálunk sem zárol tovább.
        var keep = fresh.Select(e => e.Uid).ToHashSet(StringComparer.Ordinal);
        foreach (var block in existing.Where(x => x.ExternalUid is null || !keep.Contains(x.ExternalUid)))
            _db.CalendarBlocks.Remove(block);

        feed.LastStatus = IcalSyncStatus.Ok;
        feed.LastSuccessAtUtc = DateTime.UtcNow;
        feed.LastError = null;
        feed.LastEventCount = fresh.Count;
        feed.ConsecutiveFailures = 0;
        return new IcalSyncResult(true, fresh.Count, null);
    }

    private static string NoteFor(IcalFeed feed, IcalEvent ev)
    {
        var summary = string.IsNullOrWhiteSpace(ev.Summary) ? "foglalás" : ev.Summary!.Trim();
        var note = $"{feed.DisplayName}: {summary}";
        return note.Length > 300 ? note[..300] : note;
    }

    private static IcalSyncResult Fail(IcalFeed feed, string error)
    {
        feed.LastStatus = IcalSyncStatus.Failed;
        feed.LastError = error.Length > 500 ? error[..500] : error;
        feed.ConsecutiveFailures++;
        // A korábban importált zárolásokat SZÁNDÉKOSAN nem töröljük hiba esetén: egy
        // pillanatnyi hálózati hiba nem szabadíthatja fel a valóban foglalt napokat.
        return new IcalSyncResult(false, 0, error);
    }

    /// <summary>
    /// Emberi hibaüzenet a partnernek. Fontos, hogy a NÉGY eset elkülönüljön (a csatorna
    /// hibás választ ad / nincs névfeloldás / nem jön létre a kapcsolat / TLS-hiba), mert
    /// egy összevont „hálózati hiba” mellől nem derül ki, hogy a linket kell-e cserélni,
    /// vagy a szerverünk nem éri el a másik oldalt.
    /// </summary>
    private static string Describe(Exception ex) => ex switch
    {
        TaskCanceledException => "A csatorna nem válaszolt időben (időtúllépés).",
        HttpRequestException http => DescribeHttp(http),
        InvalidOperationException invalid => invalid.Message,
        _ => $"Nem sikerült letölteni a naptárat: {Innermost(ex).Message}"
    };

    private static string DescribeHttp(HttpRequestException ex)
    {
        if (ex.StatusCode is { } status)
            return $"A csatorna {(int)status} ({status}) választ adott — valószínűleg lejárt vagy elgépelt a cím.";

        var detail = Innermost(ex).Message;
        return ex.HttpRequestError switch
        {
            HttpRequestError.NameResolutionError =>
                $"A cím neve nem oldható fel (DNS): {detail}",
            HttpRequestError.ConnectionError =>
                $"Nem sikerült kapcsolódni a szerverhez: {detail}",
            HttpRequestError.SecureConnectionError =>
                $"A biztonságos (TLS) kapcsolat nem jött létre: {detail}",
            _ => $"Hálózati hiba a letöltéskor: {detail}"
        };
    }

    /// <summary>A kivétel-lánc legbelső eleme — abban van az igazi ok (pl. socket-hiba).</summary>
    private static Exception Innermost(Exception ex)
    {
        while (ex.InnerException is not null) ex = ex.InnerException;
        return ex;
    }

    /// <summary>
    /// A naptár letöltése. A címet a partner adja meg, ezért ellenőrizzük: csak http(s)
    /// mehet, és csak nyilvános cím — belső hálózati (localhost, 10.x, 192.168.x...)
    /// címekkel nem hívatjuk meg magunkat vagy a belső szolgáltatásainkat.
    /// </summary>
    private async Task<string> DownloadAsync(string url, CancellationToken ct)
    {
        var uri = NormalizeUrl(url);

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.TryAddWithoutValidation("Accept", "text/calendar, text/plain;q=0.9, */*;q=0.8");
        request.Headers.TryAddWithoutValidation("User-Agent", "Szallaster-iCal-Sync/1.0 (+https://szallaster.hu)");

        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        if (response.Content.Headers.ContentLength > MaxFeedBytes)
            throw new InvalidOperationException("A naptár túl nagy (5 MB felett).");

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);
        var buffer = new char[8192];
        var text = new System.Text.StringBuilder();
        int read;
        while ((read = await reader.ReadAsync(buffer, ct)) > 0)
        {
            text.Append(buffer, 0, read);
            if (text.Length > MaxFeedBytes)
                throw new InvalidOperationException("A naptár túl nagy (5 MB felett).");
        }

        var content = text.ToString();
        if (!content.Contains("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("A megadott cím nem naptárat ad vissza (hiányzik a BEGIN:VCALENDAR).");

        return content;
    }

    /// <summary>
    /// Cím ellenőrzése és normalizálása. A csatornák néha webcal:// előtaggal adják a
    /// linket (a naptáralkalmazások ezt értik) — az ugyanaz a tartalom https-en.
    /// </summary>
    public static Uri NormalizeUrl(string url)
    {
        var text = (url ?? string.Empty).Trim();
        if (text.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase))
            text = "https://" + text["webcal://".Length..];

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new InvalidOperationException("Érvénytelen cím — http:// vagy https:// kezdetű iCal linket várunk.");

        if (IsPrivateHost(uri.Host))
            throw new InvalidOperationException("Belső hálózati cím nem használható.");

        return uri;
    }

    /// <summary>Belső hálózati cím-e (a partner címén keresztüli befelé hívás ellen).</summary>
    private static bool IsPrivateHost(string host)
    {
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) return true;

        IPAddress[] addresses;
        if (IPAddress.TryParse(host, out var literal))
        {
            addresses = new[] { literal };
        }
        else
        {
            try { addresses = Dns.GetHostAddresses(host); }
            catch { return false; } // Feloldhatatlan név: a letöltés úgyis hibára fut.
        }

        return addresses.Any(IsPrivate);
    }

    private static bool IsPrivate(IPAddress ip)
    {
        if (IPAddress.IsLoopback(ip)) return true;

        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = ip.GetAddressBytes();
            return b[0] == 10                                   // 10.0.0.0/8
                   || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) // 172.16.0.0/12
                   || (b[0] == 192 && b[1] == 168)              // 192.168.0.0/16
                   || (b[0] == 169 && b[1] == 254)              // link-local
                   || b[0] == 0;
        }

        return ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal;
    }
}
