using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using foglalas.Data;
using foglalas.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace foglalas.Services.Ai;

/// <summary>Az AI által átírt szerkesztő-állapot + egy rövid összefoglaló a változásokról.</summary>
public record AiPageEdit(SiteContent Site, PageContent Page, string Summary);

/// <summary>
/// AI-os weboldal-szerkesztés (CSAK admin-módban — a végpont ellenőrzi, a partnerek nem érik el).
/// Az admin szabad szöveges utasítása alapján a modell a szerkesztő teljes állapotát (közös
/// design + az aktuális oldal szekciói) írja át, és ugyanabban a JSON-formában adja vissza.
/// Az eredmény csak a szerkesztőbe töltődik — mentés/publikálás a szokásos gombokkal.
/// Használata nem korlátozott.
/// </summary>
public class AiPageEditService
{
    private static readonly HashSet<string> SectionTypes = new() { "hero", "richText", "imageText", "gallery", "band" };
    private const int MaxInstructionLength = 4000;

    private readonly AppDbContext _db;
    private readonly OpenAiClient _client;
    private readonly AiOptions _options;

    public AiPageEditService(AppDbContext db, OpenAiClient client, IOptions<AiOptions> options)
    {
        _db = db;
        _client = client;
        _options = options.Value;
    }

    public bool Enabled => _options.Enabled;

    public async Task<AiPageEdit> EditAsync(int workspaceId, Page page, SiteContent site, PageContent content,
        string instruction, CancellationToken ct = default)
    {
        if (!_options.Enabled) throw new AiEmailException("Az AI nincs beállítva ezen a rendszeren.");

        instruction = (instruction ?? "").Trim();
        if (instruction.Length > MaxInstructionLength) instruction = instruction[..MaxInstructionLength];

        var state = new JsonObject
        {
            ["site"] = JsonNode.Parse(site.ToJson()),
            ["page"] = JsonNode.Parse(content.ToJson())
        };

        var messages = new JsonArray
        {
            new JsonObject { ["role"] = "system", ["content"] = await BuildSystemPromptAsync(workspaceId, page, ct) },
            new JsonObject
            {
                ["role"] = "user",
                ["content"] = "A szerkesztő JELENLEGI állapota:\n" + state.ToJsonString()
                              + "\n\nAz admin utasítása:\n<<<\n" + instruction + "\n>>>"
            }
        };

        var reply = await _client.CompleteAsync(messages, null, ct, maxTokens: 12000, jsonResponse: true, temperature: 0.4);
        return Parse(reply["content"]?.GetValue<string>(), site, content);
    }

    // ---------- Rendszerüzenet ----------

    private async Task<string> BuildSystemPromptAsync(int workspaceId, Page page, CancellationToken ct)
    {
        var ws = await _db.Workspaces.AsNoTracking()
            .Where(w => w.Id == workspaceId)
            .Select(w => new { w.Name, w.Slug })
            .FirstOrDefaultAsync(ct);
        var pages = await _db.Pages.AsNoTracking()
            .Where(p => p.WorkspaceId == workspaceId)
            .OrderBy(p => p.Title)
            .Select(p => new { p.Title, p.Slug })
            .ToListAsync(ct);
        var properties = await _db.Properties.AsNoTracking()
            .Where(p => p.WorkspaceId == workspaceId && p.IsActive)
            .Select(p => new { p.Name, p.City, p.ShortDescription, Photos = p.Photos.OrderBy(x => x.SortOrder).Select(x => x.Url).Take(8).ToList() })
            .ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine("""
            Te a Szállástér weboldal-szerkesztőjének AI-asszisztense vagy. EGYETLEN feladatod: egy szállásadó
            partner weboldalának szerkesztő-állapotát (JSON) átírni az admin utasítása szerint. Más feladatot
            (kérdés megválaszolása, kód, egyéb téma) nem végzel — ilyenkor a weboldalt változatlanul adod vissza,
            és a summary-ben jelzed, hogy ez nem weboldal-szerkesztési kérés.

            AZ ÁLLAPOT SZERKEZETE
            {"site": <közös design, MINDEN aloldalra érvényes>, "page": {"sections": [<az aktuális oldal szekciói>]}}

            site:
            - theme: { palette: "forest"|"lavender"|"terracotta"|"slate", animations: bool,
                primaryColor, accentColor, headingColor, textColor, bgColor: "#rrggbb" vagy null (null = palettából),
                headingFont: "Cormorant Garamond"|"Playfair Display"|"EB Garamond"|"Marcellus",
                bodyFont: "Jost"|"Poppins"|"Mulish", cornerRadius: 0–40 }
            - brand: { name, sub } — fejléc logó-szöveg
            - menu: [{ label, href, children?: [...] }] — fejléc menü
            - ctaLabel, ctaHref — a fejléc kiemelt (foglalás) gombja
            - footer: { visible, text, showMenu, copyright }
            - propertyPage: a foglalási (szállás-) oldal színei és blokk-kapcsolói — csak kifejezett kérésre módosítsd.

            section: { id, type, visible: bool, anim: "up"|"scale"|"left"|"right"|"none", data: {...} }
            A type és a data szerkezete:
            - hero: { title, subtitle, imageUrl, buttons: [{ label, href }] } — nagy nyitókép
            - richText: { heading, html } — html: <p>, <h2>, <h3>, <strong>, <em>, <ul>/<ol>/<li>, <a href>, inline style megengedett
            - imageText: { heading, html, imageUrl, imageSide: "left"|"right" }
            - gallery: { heading, intro, images: [{ url, caption }], groups: [{ title, images: [{ url, caption }] }] }
              (caption = a kép jobb alsó sarkában megjelenő felirat; groups = csoportok a galérián belül)
            - band: { text, ctaLabel, ctaHref } — kiemelt színes sáv gombbal

            SZABÁLYOK
            - Pontosan a fenti szerkezetet használd; más szekció-típust ne találj ki.
            - A változatlan szekciók "id"-ját tartsd meg; új szekciónak adj új, egyedi id-t (pl. "ai1x9k").
            - Amit az utasítás nem érint, azt NE változtasd meg (szövegek, képek, linkek, beállítások).
            - Képként a meglévő kép-URL-eket, a lent felsorolt szállásfotókat, vagy https://images.unsplash.com/
              képeket használhatsz. Kitalált URL-t ne írj.
            - Linkek: a lent felsorolt saját oldalak / foglalási oldal, "#horgony", vagy az admin által megadott URL.
            - Script, iframe, eseménykezelő (onclick...) és javascript: link tilos.
            - A szövegek magyarul legyenek, hacsak az utasítás mást nem kér. Ne találj ki tényeket (árat, címet,
              szolgáltatást) — a lenti szállásadatokra támaszkodj, vagy semleges megfogalmazást használj.

            VÁLASZ: egyetlen JSON objektum, más szöveg nélkül:
            {"site": {...}, "page": {"sections": [...]}, "summary": "<1-3 mondat magyarul: mit változtattál>"}
            """);

        sb.AppendLine();
        sb.AppendLine($"MUNKATERÜLET: {ws?.Name ?? "-"}");
        sb.AppendLine($"SZERKESZTETT OLDAL: „{page.Title}” (/{page.Slug})");
        sb.AppendLine($"FOGLALÁSI OLDAL LINKJE: {Slugs.BookingUrl(workspaceId, ws?.Slug)}");
        if (pages.Count > 0)
        {
            sb.AppendLine("SAJÁT OLDALAK (linkelhetők):");
            foreach (var p in pages) sb.AppendLine($"- {p.Title}: {Slugs.PageUrl(workspaceId, ws?.Slug, p.Slug)}");
        }
        if (properties.Count > 0)
        {
            sb.AppendLine("A PARTNER SZÁLLÁSAI (tények a szövegekhez, fotók a képekhez):");
            foreach (var p in properties)
            {
                sb.AppendLine($"- {p.Name}{(string.IsNullOrWhiteSpace(p.City) ? "" : $" ({p.City})")}" +
                              $"{(string.IsNullOrWhiteSpace(p.ShortDescription) ? "" : $" — {p.ShortDescription}")}");
                foreach (var url in p.Photos) sb.AppendLine($"    fotó: {url}");
            }
        }
        return sb.ToString();
    }

    // ---------- Válasz ellenőrzése ----------

    private static AiPageEdit Parse(string? content, SiteContent oldSite, PageContent oldPage)
    {
        JsonObject? root;
        try { root = string.IsNullOrWhiteSpace(content) ? null : JsonNode.Parse(content) as JsonObject; }
        catch (JsonException) { root = null; }
        if (root?["page"]?["sections"] is not JsonArray)
            throw new AiEmailException("Az AI nem adott használható oldalt. Fogalmazd meg másként az utasítást.");

        SanitizeHtmlFields(root);

        var site = root["site"] is JsonObject siteNode ? SiteContent.FromJson(siteNode.ToJsonString()) : oldSite;
        var page = PageContent.FromJson(root["page"]!.ToJsonString());

        // Ismeretlen típusú szekció nem kerülhet be; az id-k egyediek és nem üresek.
        var ids = new HashSet<string>();
        page.Sections = page.Sections
            .Where(s => SectionTypes.Contains(s.Type))
            .Select(s =>
            {
                if (string.IsNullOrWhiteSpace(s.Id) || !ids.Add(s.Id))
                {
                    s.Id = "s" + Guid.NewGuid().ToString("N")[..7];
                    ids.Add(s.Id);
                }
                return s;
            })
            .ToList();
        if (page.Sections.Count == 0 && oldPage.Sections.Count > 0)
            throw new AiEmailException("Az AI üres oldalt adott vissza — a változtatás nem került be.");

        var summary = root["summary"] is JsonValue v && v.TryGetValue<string>(out var text) ? text.Trim() : "";
        return new AiPageEdit(site, page, string.IsNullOrWhiteSpace(summary) ? "Kész." : summary);
    }

    /// <summary>Minden "html" kulcsú szöveg (richText/imageText tartalma, footer szöveg...) tisztítása.</summary>
    private static void SanitizeHtmlFields(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var (key, child) in obj.ToList())
                {
                    if (key == "html" && child is JsonValue val && val.TryGetValue<string>(out var html))
                        obj[key] = AiEmailTemplateService.Sanitize(html);
                    else
                        SanitizeHtmlFields(child);
                }
                break;
            case JsonArray arr:
                foreach (var child in arr) SanitizeHtmlFields(child);
                break;
        }
    }
}
