using foglalas.Services;

namespace foglalas.Middleware;

/// <summary>
/// Minden kezeletlen kivételt a LogEntry táblába ír a részletes stack trace-szel,
/// majd továbbengedi (a szokásos hibaoldal/hibakezelő jelenik meg).
/// </summary>
public class ExceptionLoggingMiddleware
{
    private readonly RequestDelegate _next;

    public ExceptionLoggingMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, IActivityLogger logger)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await logger.ErrorAsync(
                source: "UnhandledException",
                action: "Request",
                message: $"{context.Request.Method} {context.Request.Path} kezeletlen hiba: {ex.Message}",
                ex: ex);
            throw;
        }
    }
}
