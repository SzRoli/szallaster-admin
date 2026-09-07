using System.Net;
using System.Security.Claims;
using foglalas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace foglalas.Controllers;

/// <summary>A lebegő hibajelentő widget (Views/Shared/_Layout.cshtml) végpontja — csak
/// bejelentkezett felhasználó küldhet vele üzenetet a support postafiókba.</summary>
[Authorize]
public class SupportController : Controller
{
    private readonly IEmailSender _sender;
    private readonly AppOptions _app;
    private readonly IActivityLogger _log;

    public SupportController(IEmailSender sender, IOptions<AppOptions> app, IActivityLogger log)
    {
        _sender = sender;
        _app = app.Value;
        _log = log;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportBug([FromForm] string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return BadRequest(new { ok = false, error = "Írj be egy megjegyzést." });

        if (string.IsNullOrWhiteSpace(_app.SupportEmail))
            return StatusCode(500, new { ok = false, error = "A support email cím nincs beállítva." });

        var name = User.FindFirstValue(ClaimTypes.Name) ?? "";
        var email = User.FindFirstValue(ClaimTypes.Email) ?? "";

        var body = $"""
            <p>Új hibajelentés érkezett az admin felületről.</p>
            <p><strong>Felhasználó:</strong> {WebUtility.HtmlEncode(name)}<br/>
            <strong>Email:</strong> {WebUtility.HtmlEncode(email)}</p>
            <p><strong>Megjegyzés:</strong><br/>{WebUtility.HtmlEncode(message).Replace("\n", "<br/>")}</p>
            """;

        await _log.InfoAsync("SupportController.ReportBug", "Send", $"Hibajelentés küldve ({email}).");
        await _sender.SendAsync(_app.SupportEmail, $"Hibajelentés — {name}", body);

        return Ok(new { ok = true });
    }
}
