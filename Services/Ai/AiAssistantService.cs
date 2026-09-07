using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using foglalas.Data;
using foglalas.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace foglalas.Services.Ai;

/// <summary>Egy megválaszolt kérdés eredménye a végpont számára.</summary>
public record AiAnswer(int ConversationId, string Title, string Reply, string? Sql, int RemainingToday);

/// <summary>Ha a partner elérte a napi keretét, ezzel száll el a hívás (a végpont 429-et ad).</summary>
public class AiLimitReachedException : Exception
{
    public AiLimitReachedException(string message) : base(message) { }
}

/// <summary>
/// Az AI súgó agya: összerakja a rendszerüzenetet (kézikönyv + adatséma), lefuttatja a
/// modell-hívás ↔ adatlekérdezés körét, és elmenti a beszélgetést.
///
/// A modell KIZÁRÓLAG a run_sql eszközön keresztül lát adatot, az pedig csak ellenőrzött,
/// a partnerre szűrt SELECT-et futtat (AiSqlGuard + AiDataSchema + AiQueryRunner).
/// </summary>
public class AiAssistantService
{
    private readonly AppDbContext _db;
    private readonly OpenAiClient _client;
    private readonly AiQueryRunner _runner;
    private readonly AiKnowledgeBase _knowledge;
    private readonly AiOptions _options;
    private readonly IActivityLogger _log;

    public AiAssistantService(AppDbContext db, OpenAiClient client, AiQueryRunner runner,
        AiKnowledgeBase knowledge, IOptions<AiOptions> options, IActivityLogger log)
    {
        _db = db;
        _client = client;
        _runner = runner;
        _knowledge = knowledge;
        _options = options.Value;
        _log = log;
    }

    public bool Enabled => _options.Enabled;

    public int DailyLimit => _options.DailyMessageLimit;

    /// <summary>Hány kérdést küldhet még be ma a partner.</summary>
    public async Task<int> RemainingTodayAsync(int partnerId, CancellationToken ct = default)
    {
        var used = await UsedTodayAsync(partnerId, ct);
        return Math.Max(0, _options.DailyMessageLimit - used);
    }

    /// <summary>
    /// Megválaszol egy kérdést. Új beszélgetést kezd, ha a <paramref name="conversationId"/> null;
    /// egyébként a meglévőt folytatja (csak ha a partneré).
    /// </summary>
    public async Task<AiAnswer> AskAsync(int partnerId, int workspaceId, int? conversationId, string question,
        CancellationToken ct = default)
    {
        if (!_options.Enabled)
            throw new InvalidOperationException("Az AI súgó nincs beállítva (hiányzó OpenAI kulcs).");

        question = question.Trim();
        if (question.Length > 2000) question = question[..2000];

        var used = await UsedTodayAsync(partnerId, ct);
        if (used >= _options.DailyMessageLimit)
            throw new AiLimitReachedException(
                $"Elérted a napi {_options.DailyMessageLimit} kérdésből álló kereted. Holnap újra kérdezhetsz.");

        var conversation = await LoadOrCreateAsync(partnerId, workspaceId, conversationId, question, ct);

        // A partner kérdése azonnal mentésre kerül: a napi keretet akkor is fogyasztja, ha a
        // modell hívása később hibára fut — így nem lehet újrapróbálgatással megkerülni.
        var userMessage = new ChatMessage
        {
            ConversationId = conversation.Id,
            Role = ChatRole.User,
            Content = question
        };
        _db.ChatMessages.Add(userMessage);
        conversation.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var history = await _db.ChatMessages.AsNoTracking()
            .Where(m => m.ConversationId == conversation.Id && m.Id != userMessage.Id)
            .OrderByDescending(m => m.Id)
            .Take(_options.HistoryMessageLimit)
            .ToListAsync(ct);
        history.Reverse();

        var messages = new JsonArray
        {
            new JsonObject { ["role"] = "system", ["content"] = await BuildSystemPromptAsync(partnerId, workspaceId, ct) }
        };
        foreach (var m in history)
        {
            messages.Add(new JsonObject
            {
                ["role"] = m.Role == ChatRole.User ? "user" : "assistant",
                ["content"] = m.Content
            });
        }
        messages.Add(new JsonObject { ["role"] = "user", ["content"] = question });

        var (reply, sql) = await RunConversationAsync(messages, partnerId, ct);

        _db.ChatMessages.Add(new ChatMessage
        {
            ConversationId = conversation.Id,
            Role = ChatRole.Assistant,
            Content = reply,
            Sql = sql
        });
        conversation.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return new AiAnswer(conversation.Id, conversation.Title, reply, sql,
            Math.Max(0, _options.DailyMessageLimit - (used + 1)));
    }

    // ---------- A modell-hívás ↔ lekérdezés kör ----------

    private async Task<(string Reply, string? Sql)> RunConversationAsync(JsonArray messages, int partnerId,
        CancellationToken ct)
    {
        var tools = BuildTools();
        var executed = new List<string>();

        for (var round = 0; round <= _options.MaxToolCalls; round++)
        {
            // Az utolsó körben már nem adunk eszközt: ilyenkor a modellnek válaszolnia KELL
            // abból, amit addig megtudott (különben végtelen lekérdezés-sorozat lenne).
            var last = round == _options.MaxToolCalls;
            var message = await _client.CompleteAsync(messages, last ? null : tools, ct);
            messages.Add(message.DeepClone());

            var calls = message["tool_calls"] as JsonArray;
            if (calls is null || calls.Count == 0 || last)
            {
                var content = message["content"]?.GetValue<string>();
                var reply = string.IsNullOrWhiteSpace(content)
                    ? "Erre most nem tudok válaszolni. Próbáld meg más megfogalmazásban!"
                    : content.Trim();
                return (reply, executed.Count == 0 ? null : string.Join("\n", executed));
            }

            foreach (var call in calls)
            {
                var id = call?["id"]?.GetValue<string>() ?? "";
                var arguments = call?["function"]?["arguments"]?.GetValue<string>() ?? "{}";
                var sql = ReadSqlArgument(arguments);
                executed.Add(sql);

                var result = await _runner.RunAsync(sql, partnerId, ct);
                messages.Add(new JsonObject
                {
                    ["role"] = "tool",
                    ["tool_call_id"] = id,
                    ["content"] = result.Ok ? result.Text : $"HIBA: {result.Error}"
                });

                if (!result.Ok)
                    await _log.WarnAsync("AiAssistantService", "SqlRejected", $"{result.Error} — {sql}");
            }
        }

        return ("Erre most nem tudok válaszolni. Próbáld meg más megfogalmazásban!", null);
    }

    private static string ReadSqlArgument(string argumentsJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(argumentsJson);
            return doc.RootElement.TryGetProperty("sql", out var value) ? value.GetString() ?? "" : "";
        }
        catch (JsonException)
        {
            return "";
        }
    }

    private static JsonArray BuildTools() => new()
    {
        new JsonObject
        {
            ["type"] = "function",
            ["function"] = new JsonObject
            {
                ["name"] = "run_sql",
                ["description"] =
                    "Lefuttat EGYETLEN SQL Server SELECT lekérdezést a partner saját adatain. "
                    + "Csak a rendszerüzenetben felsorolt v* nézetek használhatók. Írás (INSERT/UPDATE/DELETE) nem lehetséges.",
                ["parameters"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject
                    {
                        ["sql"] = new JsonObject
                        {
                            ["type"] = "string",
                            ["description"] = "A SELECT lekérdezés. Pontosvessző, megjegyzés és CTE nélkül."
                        }
                    },
                    ["required"] = new JsonArray { "sql" },
                    ["additionalProperties"] = false
                }
            }
        }
    };

    // ---------- Rendszerüzenet ----------

    private async Task<string> BuildSystemPromptAsync(int partnerId, int workspaceId, CancellationToken ct)
    {
        var partner = await _db.Partners.AsNoTracking()
            .Where(p => p.Id == partnerId)
            .Select(p => new { p.DisplayName, p.Email })
            .FirstOrDefaultAsync(ct);

        var workspace = await _db.Workspaces.AsNoTracking()
            .Where(w => w.Id == workspaceId)
            .Select(w => new { w.Name, w.Slug })
            .FirstOrDefaultAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine("""
            Te a Szállástér (szallaster.hu) partner-adminisztrációs rendszer beépített súgója vagy.
            A felhasználó egy szállásadó partner, aki ezt a felületet használja.

            VISELKEDÉS
            - Mindig magyarul, tegeződve, tömören és konkrétan válaszolj.
            - "Hogyan csináljam?" típusú kérdésre KIZÁRÓLAG az alábbi kézikönyv alapján válaszolj,
              és mindig add meg a pontos útvonalat (pl. "Bal menü → Szállások → Szálláshelyek → + Új szálláshely").
            - Ha a kézikönyv nem tartalmazza a választ, mondd ki őszintén, és javasold a hibajelentő
              gombot (jobb alsó sarok ＋ → 🐞) vagy a support@szallaster.hu címet. NE találj ki funkciót.
            - Adatra vonatkozó kérdésnél (hány, mennyi, melyik, mikor, statisztika) HASZNÁLD a run_sql eszközt.
              Soha ne becsülj: ha nem futtattál lekérdezést, ne állíts számot.
            - A számokat magyarosan írd (ezres szóköz, Ft), a dátumokat éééé. hh. nn. alakban.
            - Ha a lekérdezés nem ad találatot, mondd ki, hogy nincs ilyen adat.
            - Válaszd rövid bekezdésekre vagy felsorolásra a választ. Ne írj SQL-t a válaszba.
            - Csak ezzel a rendszerrel kapcsolatos kérdésekre válaszolj; egyébként udvariasan tereld vissza.

            ADATHOZZÁFÉRÉS
            - A run_sql csak SELECT-et futtat, és minden nézet eleve a bejelentkezett partner adataira szűrt.
            - Módosítani (létrehozni, átírni, törölni) semmit nem tudsz. Ha ilyet kérnek, mondd el,
              hol tudja a partner maga elvégezni a kézikönyv szerint.
            - Egy lekérdezés = egy SELECT, pontosvessző, megjegyzés és WITH nélkül. Nagy táblánál
              használj TOP-ot és összesítést (COUNT, SUM, AVG, GROUP BY).
            """);

        sb.AppendLine();
        sb.AppendLine($"MAI DÁTUM: {DateTime.Today:yyyy-MM-dd} ({DateTime.Today:dddd}).");
        sb.AppendLine($"BEJELENTKEZETT PARTNER: {partner?.DisplayName ?? partner?.Email ?? "ismeretlen"}.");
        sb.AppendLine($"AKTUÁLIS MUNKATERÜLET: {workspace?.Name ?? "-"} (Id: {workspaceId}, vendéglink azonosító: {workspace?.Slug ?? "nincs beállítva"}).");
        sb.AppendLine("Ha a partnernek több munkaterülete van, az adatkérdéseknél alapból mindet vedd figyelembe, de jelezd a bontást.");

        sb.AppendLine();
        sb.AppendLine("=== ADATSÉMA (run_sql) ===");
        sb.AppendLine(AiDataSchema.Doc);

        var manual = _knowledge.Manual;
        if (!string.IsNullOrWhiteSpace(manual))
        {
            sb.AppendLine();
            sb.AppendLine("=== FELHASZNÁLÓI KÉZIKÖNYV ===");
            sb.AppendLine(manual);
        }

        return sb.ToString();
    }

    // ---------- Beszélgetések ----------

    private async Task<ChatConversation> LoadOrCreateAsync(int partnerId, int workspaceId, int? conversationId,
        string question, CancellationToken ct)
    {
        if (conversationId is int id)
        {
            var existing = await _db.ChatConversations.FirstOrDefaultAsync(c => c.Id == id && c.PartnerId == partnerId, ct);
            if (existing is not null) return existing;
        }

        var conversation = new ChatConversation
        {
            PartnerId = partnerId,
            WorkspaceId = workspaceId,
            Title = MakeTitle(question)
        };
        _db.ChatConversations.Add(conversation);
        await _db.SaveChangesAsync(ct);
        return conversation;
    }

    /// <summary>Az első kérdés első mondata/60 karaktere lesz a beszélgetés címe.</summary>
    private static string MakeTitle(string question)
    {
        var text = question.Replace('\n', ' ').Replace('\r', ' ').Trim();
        if (text.Length <= 60) return text.Length == 0 ? "Új csevegés" : text;
        return text[..60].TrimEnd() + "…";
    }

    private async Task<int> UsedTodayAsync(int partnerId, CancellationToken ct)
    {
        // A nap a szerver helyi ideje szerint fordul (magyar idő), a tárolás viszont UTC.
        var dayStartUtc = DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Local).ToUniversalTime();

        return await _db.ChatMessages.AsNoTracking()
            .Where(m => m.Role == ChatRole.User
                        && m.CreatedAtUtc >= dayStartUtc
                        && _db.ChatConversations.Any(c => c.Id == m.ConversationId && c.PartnerId == partnerId))
            .CountAsync(ct);
    }
}
