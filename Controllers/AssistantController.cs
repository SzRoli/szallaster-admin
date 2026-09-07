using foglalas.Data;
using foglalas.Models;
using foglalas.Services;
using foglalas.Services.Ai;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Controllers;

/// <summary>
/// Az AI súgó (Views/Shared/_AiHelper.cshtml lebegő panel) végpontjai. Minden művelet a
/// bejelentkezett partner saját beszélgetéseire korlátozódik — az azonosítókat sosem
/// fogadjuk el ellenőrzés nélkül.
/// </summary>
[Authorize]
public class AssistantController : Controller
{
    private readonly AppDbContext _db;
    private readonly AiAssistantService _assistant;
    private readonly CurrentWorkspaceService _workspace;
    private readonly IActivityLogger _log;

    public AssistantController(AppDbContext db, AiAssistantService assistant,
        CurrentWorkspaceService workspace, IActivityLogger log)
    {
        _db = db;
        _assistant = assistant;
        _workspace = workspace;
        _log = log;
    }

    /// <summary>A panel megnyitásakor: be van-e kapcsolva a súgó, és mennyi a mai keret.</summary>
    [HttpGet]
    public async Task<IActionResult> Status()
    {
        var partnerId = User.GetPartnerId()!.Value;
        return Ok(new
        {
            enabled = _assistant.Enabled,
            limit = _assistant.DailyLimit,
            remaining = _assistant.Enabled ? await _assistant.RemainingTodayAsync(partnerId) : 0
        });
    }

    /// <summary>Az előzmények listája (legutóbb használt elöl).</summary>
    [HttpGet]
    public async Task<IActionResult> Conversations()
    {
        var partnerId = User.GetPartnerId()!.Value;

        var items = await _db.ChatConversations.AsNoTracking()
            .Where(c => c.PartnerId == partnerId)
            .OrderByDescending(c => c.UpdatedAtUtc)
            .Take(50)
            .Select(c => new
            {
                id = c.Id,
                title = c.Title,
                updatedAt = c.UpdatedAtUtc,
                messageCount = c.Messages.Count
            })
            .ToListAsync();

        return Ok(items);
    }

    /// <summary>Egy korábbi beszélgetés megnyitása (folytatásra).</summary>
    [HttpGet]
    public async Task<IActionResult> Conversation(int id)
    {
        var partnerId = User.GetPartnerId()!.Value;

        var conversation = await _db.ChatConversations.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id && c.PartnerId == partnerId);
        if (conversation is null) return NotFound();

        var messages = await _db.ChatMessages.AsNoTracking()
            .Where(m => m.ConversationId == id)
            .OrderBy(m => m.Id)
            .Select(m => new
            {
                role = m.Role == ChatRole.User ? "user" : "assistant",
                content = m.Content,
                sql = m.Sql,
                createdAt = m.CreatedAtUtc
            })
            .ToListAsync();

        return Ok(new { id = conversation.Id, title = conversation.Title, messages });
    }

    /// <summary>Kérdés beküldése — új beszélgetésbe (conversationId nélkül) vagy meglévő folytatásaként.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Send([FromForm] string message, [FromForm] int? conversationId)
    {
        if (string.IsNullOrWhiteSpace(message))
            return BadRequest(new { error = "Írd be a kérdésed." });

        var partnerId = User.GetPartnerId()!.Value;
        var workspaceId = await _workspace.GetIdAsync();

        try
        {
            var answer = await _assistant.AskAsync(partnerId, workspaceId, conversationId, message, HttpContext.RequestAborted);
            return Ok(new
            {
                conversationId = answer.ConversationId,
                title = answer.Title,
                reply = answer.Reply,
                remaining = answer.RemainingToday
            });
        }
        catch (AiLimitReachedException ex)
        {
            return StatusCode(429, new { error = ex.Message });
        }
        catch (Exception ex)
        {
            await _log.ErrorAsync("AssistantController.Send", "AiFailed", "Az AI súgó válasza sikertelen.", ex);
            return StatusCode(500, new { error = "Az AI súgó most nem elérhető. Próbáld meg pár perc múlva." });
        }
    }

    /// <summary>Beszélgetés törlése az előzményekből (az üzenetei is törlődnek).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConversation(int id)
    {
        var partnerId = User.GetPartnerId()!.Value;

        var conversation = await _db.ChatConversations
            .FirstOrDefaultAsync(c => c.Id == id && c.PartnerId == partnerId);
        if (conversation is null) return NotFound();

        _db.ChatConversations.Remove(conversation);
        await _db.SaveChangesAsync();

        return Ok(new { ok = true });
    }
}
