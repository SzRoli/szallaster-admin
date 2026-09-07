using foglalas.Models;

namespace foglalas.Services;

/// <summary>
/// Központi napló: minden művelet és hiba ide kerül (LogEntry tábla).
/// A HttpContext-ből automatikusan kitölti a partnert, az útvonalat és az IP-t.
/// </summary>
public interface IActivityLogger
{
    Task LogAsync(LogLevelKind level, string source, string action, string? message, string? detail = null);

    Task InfoAsync(string source, string action, string? message = null);

    Task WarnAsync(string source, string action, string? message = null);

    Task ErrorAsync(string source, string action, string? message, Exception ex);
}
