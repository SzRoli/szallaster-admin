using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace foglalas.Services.Ai;

/// <summary>
/// Vékony kliens az OpenAI chat-completions végpontjához. Szándékosan JsonNode-okkal
/// dolgozik: a modell válaszüzenetét (a tool-hívásokkal együtt) változtatás nélkül vissza
/// kell tudnunk fűzni a következő kérésbe, ehhez a nyers JSON a legegyszerűbb.
/// </summary>
public class OpenAiClient
{
    private const string Endpoint = "https://api.openai.com/v1/chat/completions";

    private readonly HttpClient _http;
    private readonly AiOptions _options;

    public OpenAiClient(HttpClient http, IOptions<AiOptions> options)
    {
        _http = http;
        _options = options.Value;
    }

    /// <summary>Egy kör a modellel. A visszaadott node a "message" objektum (content és/vagy tool_calls).</summary>
    public async Task<JsonNode> CompleteAsync(JsonArray messages, JsonArray? tools, CancellationToken ct = default)
    {
        var body = new JsonObject
        {
            ["model"] = _options.Model,
            ["messages"] = messages.DeepClone(),
            ["temperature"] = 0.2,
            ["max_tokens"] = 1200
        };

        if (tools is not null && tools.Count > 0)
        {
            body["tools"] = tools.DeepClone();
            body["tool_choice"] = "auto";
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");

        using var response = await _http.SendAsync(request, ct);
        var payload = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            var detail = payload.Length > 500 ? payload[..500] : payload;
            throw new InvalidOperationException($"OpenAI hiba ({(int)response.StatusCode}): {detail}");
        }

        var message = JsonNode.Parse(payload)?["choices"]?[0]?["message"];
        if (message is null)
            throw new InvalidOperationException("Az OpenAI válasza értelmezhetetlen volt.");

        return message;
    }
}
