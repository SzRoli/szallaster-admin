using System.Text.RegularExpressions;
using foglalas.Data;
using foglalas.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace foglalas.Services;

/// <summary>SMTP beállítások az appsettings.json "EmailSettings" szekciójából.</summary>
public class EmailOptions
{
    public string FromAddress { get; set; } = "";
    public string FromName { get; set; } = "Foglalás";
    public string SmtpHost { get; set; } = "";
    public int SmtpPort { get; set; } = 587;
    public string SmtpUser { get; set; } = "";
    public string SmtpPass { get; set; } = "";
}

public interface IEmailSender
{
    /// <summary>resentFromId: csak az admin email-napló "Újraküldés" funkciója adja meg — jelzi,
    /// melyik korábbi SentEmail sor újraküldése ez.</summary>
    Task SendAsync(string to, string subject, string htmlBody, long? resentFromId = null);
}

/// <summary>
/// SMTP email-küldő. Ha az Email:Enabled false (vagy nincs kitöltve a host),
/// nem küld, csak a naplóba írja a levelet — fejlesztéshez így is követhető a folyamat.
/// Minden küldési kísérletet (siker/hiba/kihagyás) elment a SentEmail táblába is —
/// ez az admin email-napló (Views/Admin/Emails.cshtml) adatforrása.
/// </summary>
public class SmtpEmailSender : IEmailSender
{
    private readonly EmailOptions _opt;
    private readonly IActivityLogger _log;
    private readonly AppDbContext _db;

    public SmtpEmailSender(IOptions<EmailOptions> opt, IActivityLogger log, AppDbContext db)
    {
        _opt = opt.Value;
        _log = log;
        _db = db;
    }

    public async Task SendAsync(string to, string subject, string htmlBody, long? resentFromId = null)
    {
        if (string.IsNullOrWhiteSpace(_opt.SmtpHost))
        {
            await _log.InfoAsync("SmtpEmailSender", "Skip",
                $"Email küldés kihagyva (SMTP nincs beállítva). Címzett: {to}, tárgy: {subject}");
            await SaveSentEmailAsync(to, subject, htmlBody, EmailSendStatus.Skipped, null, resentFromId);
            return;
        }

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_opt.FromName, _opt.FromAddress));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;

            // HTML mellé sima szöveges változat is megy — enélkül a levélszűrők szigorúbbak.
            var builder = new BodyBuilder
            {
                HtmlBody = htmlBody,
                TextBody = Regex.Replace(htmlBody, "<[^>]*>", "")
            };
            message.Body = builder.ToMessageBody();

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(_opt.SmtpHost, _opt.SmtpPort, SecureSocketOptions.StartTls);
            await smtp.AuthenticateAsync(_opt.SmtpUser, _opt.SmtpPass);
            await smtp.SendAsync(message);
            await smtp.DisconnectAsync(true);

            await _log.InfoAsync("SmtpEmailSender", "Send", $"Email elküldve: {to}, tárgy: {subject}");
            await SaveSentEmailAsync(to, subject, htmlBody, EmailSendStatus.Sent, null, resentFromId);
        }
        catch (Exception ex)
        {
            // A foglalási folyamat email-hibán ne bukjon el — naplózzuk és megyünk tovább.
            await _log.ErrorAsync("SmtpEmailSender", "SendFailed", $"Email küldés sikertelen ({to}): {ex.Message}", ex);
            await SaveSentEmailAsync(to, subject, htmlBody, EmailSendStatus.Failed, ex.Message, resentFromId);
        }
    }

    private async Task SaveSentEmailAsync(string to, string subject, string htmlBody, EmailSendStatus status,
        string? errorMessage, long? resentFromId)
    {
        try
        {
            _db.SentEmails.Add(new SentEmail
            {
                To = to,
                Subject = subject.Length > 300 ? subject[..300] : subject,
                HtmlBody = htmlBody,
                Status = status,
                ErrorMessage = errorMessage?.Length > 1000 ? errorMessage[..1000] : errorMessage,
                ResentFromId = resentFromId
            });
            await _db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // A napló-mentés hibája se törje meg a küldési folyamatot.
            await _log.ErrorAsync("SmtpEmailSender", "LogSaveFailed", "SentEmail mentése sikertelen.", ex);
        }
    }
}
