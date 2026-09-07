using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

public enum EmailSendStatus
{
    Sent = 0,
    Failed = 1,

    /// <summary>SMTP nincs beállítva — nem is próbáltunk küldeni, csak naplóztunk.</summary>
    Skipped = 2
}

/// <summary>
/// Minden IEmailSender.SendAsync hívás pillanatképe — a SmtpEmailSender menti, hogy admin
/// utólag megnézhesse/letölthesse/újraküldhesse (lásd Services/EmailSender.cs).
/// </summary>
public class SentEmail
{
    public long Id { get; set; }

    [Required, MaxLength(256)]
    public string To { get; set; } = "";

    [Required, MaxLength(300)]
    public string Subject { get; set; } = "";

    [Required]
    public string HtmlBody { get; set; } = "";

    public EmailSendStatus Status { get; set; }

    [MaxLength(1000)]
    public string? ErrorMessage { get; set; }

    /// <summary>Ha ez egy újraküldés, az eredeti SentEmail Id-ja.</summary>
    public long? ResentFromId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
