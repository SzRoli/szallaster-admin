using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

public enum EmailTemplateType
{
    /// <summary>Visszaigazolás: a foglalás beérkezett, jóváhagyásra vár.</summary>
    BookingReceived = 0,

    /// <summary>Sikeres foglalás: a partner jóváhagyta.</summary>
    BookingConfirmed = 1,

    /// <summary>Elutasítás: a partner elutasította (indoklással).</summary>
    BookingRejected = 2,

    /// <summary>Értékelés-kérés: a tartózkodás után kimenő email, benne a saját, tokenes
    /// értékelő-link (csak jóváhagyott és le nem mondott foglalásra megy ki).</summary>
    ReviewRequest = 3,

    /// <summary>Takarítási emlékeztető: a takarítás kezdete előtt megy ki a TAKARÍTÓNAK
    /// (a naptár-szabályban megadott címre), benne a saját, tokenes takarítói naptárral.</summary>
    CleaningReminder = 4,

    /// <summary>Sikeres kártyás fizetés: a foglalás jóváhagyás nélkül véglegesült (benne a lemondó link).</summary>
    BookingPaid = 5,

    /// <summary>Lemondás: a kifizetett foglalást lemondták, benne a visszatérített összeg.</summary>
    BookingCancelled = 6
}

/// <summary>
/// Partnerenként szerkeszthető email-sablon. A törzsszöveg HTML, és {{placeholder}}
/// jelölőket tartalmazhat (vendég neve, apartman, dátumok, ár, indoklás...).
/// Ha a partnernek nincs saját sablonja egy típusra, a beépített alapértelmezés megy ki.
/// </summary>
public class EmailTemplate
{
    public int Id { get; set; }

    public int WorkspaceId { get; set; }
    public Workspace? Workspace { get; set; }

    public EmailTemplateType Type { get; set; }

    [Required]
    [MaxLength(300)]
    public string Subject { get; set; } = string.Empty;

    /// <summary>HTML törzs {{placeholder}} jelölőkkel.</summary>
    [Required]
    public string HtmlBody { get; set; } = string.Empty;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
