using System.Security.Claims;
using foglalas.Data;
using foglalas.Models;

namespace foglalas.Services;

public class ActivityLogger : IActivityLogger
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<ActivityLogger> _logger;

    public ActivityLogger(IServiceScopeFactory scopeFactory, IHttpContextAccessor http, ILogger<ActivityLogger> logger)
    {
        _scopeFactory = scopeFactory;
        _http = http;
        _logger = logger;
    }

    public Task InfoAsync(string source, string action, string? message = null)
        => LogAsync(LogLevelKind.Info, source, action, message);

    public Task WarnAsync(string source, string action, string? message = null)
        => LogAsync(LogLevelKind.Warning, source, action, message);

    public Task ErrorAsync(string source, string action, string? message, Exception ex)
        => LogAsync(LogLevelKind.Error, source, action, message, ex.ToString());

    public async Task LogAsync(LogLevelKind level, string source, string action, string? message, string? detail = null)
    {
        var ctx = _http.HttpContext;
        var entry = new LogEntry
        {
            TimestampUtc = DateTime.UtcNow,
            Level = level,
            Source = Trim(source, 256),
            Action = Trim(action, 64),
            // A partner nevében dolgozó admin műveletei a partnerhez naplózódnak, de megjelölve.
            Message = Trim(ctx?.User?.ImpersonatorEmail() is string by ? $"[Admin: {by}] {message}" : message, 2000),
            Detail = detail,
            PartnerId = GetPartnerId(ctx),
            RequestPath = Trim(ctx?.Request?.Path.Value, 512),
            RequestMethod = ctx?.Request?.Method,
            IpAddress = ctx?.Connection?.RemoteIpAddress?.ToString()
        };

        try
        {
            // Friss scope + friss DbContext: a naplózás sose függjön a kérés fő
            // DbContext-jének állapotától (pl. ha épp egy elszállt mentés hívja a hiba-logot).
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.LogEntries.Add(entry);
            await db.SaveChangesAsync();
        }
        catch (Exception logEx)
        {
            // A naplózás bukása soha ne törje meg a kérést — csak a konzolra jelezzük.
            _logger.LogError(logEx, "Nem sikerült a LogEntry mentése az adatbázisba.");
        }
    }

    private static int? GetPartnerId(HttpContext? ctx)
    {
        var idStr = ctx?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idStr, out var id) ? id : null;
    }

    private static string? Trim(string? s, int max)
        => s is null ? null : (s.Length <= max ? s : s[..max]);
}
