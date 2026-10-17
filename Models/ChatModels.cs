using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>Ki írta az üzenetet az AI súgó beszélgetésében.</summary>
public enum ChatRole
{
    /// <summary>A partner kérdése.</summary>
    User = 0,

    /// <summary>Az asszisztens válasza.</summary>
    Assistant = 1
}

/// <summary>
/// Egy csevegés az AI súgóval. A partnerhez tartozik (nem a munkaterülethez), hogy a
/// beszélgetés munkaterület-váltás után is visszanyitható legyen; a WorkspaceId csak
/// azt rögzíti, honnan indult a beszélgetés.
/// </summary>
public class ChatConversation
{
    public int Id { get; set; }

    public int PartnerId { get; set; }
    public Partner? Partner { get; set; }

    /// <summary>Melyik munkaterületről indult a beszélgetés (a válaszok szűkítéséhez).</summary>
    public int WorkspaceId { get; set; }

    /// <summary>Az első kérdésből képzett rövid cím — ez látszik az előzményekben.</summary>
    [MaxLength(120)]
    public string Title { get; set; } = "Új csevegés";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Az utolsó üzenet ideje — az előzmények ez szerint rendeződnek.</summary>
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}

/// <summary>Egy üzenet a csevegésben. A modellnek küldött kontextus ezekből áll össze.</summary>
public class ChatMessage
{
    public long Id { get; set; }

    public int ConversationId { get; set; }
    public ChatConversation? Conversation { get; set; }

    public ChatRole Role { get; set; }

    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// A válaszhoz ténylegesen lefuttatott SELECT-ek (soronként egy) — átláthatóság és
    /// hibakeresés miatt tároljuk, a partner is megnézheti, mi alapján válaszolt az AI.
    /// </summary>
    public string? Sql { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Egy AI-os email-sablon generálás naplója. Ebből számoljuk a partner napi keretét
/// (AiOptions.EmailDailyLimit) — a kérés a modell hívása ELŐTT kerül mentésre, így a
/// sikertelen próbálkozás is fogyaszt (nem lehet újrapróbálgatással megkerülni).
/// </summary>
public class AiEmailGeneration
{
    public long Id { get; set; }

    public int PartnerId { get; set; }
    public Partner? Partner { get; set; }

    public int WorkspaceId { get; set; }

    public EmailTemplateType Type { get; set; }

    /// <summary>A partner leírása, ahogy beküldte (rövidítve).</summary>
    [MaxLength(2000)]
    public string Prompt { get; set; } = string.Empty;

    /// <summary>A modell érvényes sablont adott-e vissza.</summary>
    public bool Succeeded { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
