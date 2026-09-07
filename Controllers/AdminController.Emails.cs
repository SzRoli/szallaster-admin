using System.Text;
using foglalas.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>Admin email-napló: minden kiküldött email listája, HTML-előnézet, .eml letöltés, újraküldés.</summary>
public partial class AdminController
{
    public async Task<IActionResult> Emails(DateTime? from, DateTime? to, EmailSendStatus? status)
    {
        var fromUtc = (from ?? DateTime.UtcNow.AddDays(-30)).Date;
        var toUtc = (to ?? DateTime.UtcNow).Date.AddDays(1);

        var query = _db.SentEmails.AsNoTracking()
            .Where(e => e.CreatedAtUtc >= fromUtc && e.CreatedAtUtc < toUtc);
        if (status is not null)
            query = query.Where(e => e.Status == status);

        var rows = await query.OrderByDescending(e => e.CreatedAtUtc).Take(300).ToListAsync();

        ViewData["From"] = fromUtc;
        ViewData["To"] = to ?? DateTime.UtcNow.Date;
        ViewData["Status"] = status;
        if (TempData["Message"] is string msg) ViewData["Message"] = msg;
        if (TempData["Error"] is string err) ViewData["Error"] = err;

        return View(rows);
    }

    public async Task<IActionResult> EmailDetail(long id)
    {
        var email = await _db.SentEmails.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (email is null) return NotFound();
        return View(email);
    }

    public async Task<IActionResult> EmailDownload(long id)
    {
        var email = await _db.SentEmails.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (email is null) return NotFound();

        var eml = $"""
            From: {email.To}
            To: {email.To}
            Subject: {email.Subject}
            Date: {email.CreatedAtUtc:R}
            MIME-Version: 1.0
            Content-Type: text/html; charset=utf-8

            {email.HtmlBody}
            """;
        var bytes = Encoding.UTF8.GetBytes(eml);
        return File(bytes, "message/rfc822", $"email-{email.Id}.eml");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EmailResend(long id, string to, [FromServices] Services.IEmailSender email)
    {
        var original = await _db.SentEmails.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (original is null || string.IsNullOrWhiteSpace(to))
        {
            TempData["Error"] = "Nem sikerült újraküldeni.";
            return RedirectToAction(nameof(EmailDetail), new { id });
        }

        await email.SendAsync(to.Trim(), original.Subject, original.HtmlBody, resentFromId: original.Id);

        await _log.InfoAsync("AdminController.EmailResend", "Resend", $"Email #{id} újraküldve ide: {to}.");
        TempData["Message"] = "Az email újraküldve.";
        return RedirectToAction(nameof(Emails));
    }
}
