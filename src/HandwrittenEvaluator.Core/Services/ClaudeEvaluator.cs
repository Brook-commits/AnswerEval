using System.Text;
using System.Text.Json;
using HandwrittenEvaluator.Core.Models;

namespace HandwrittenEvaluator.Core.Services;

public sealed class ClaudeApiException : Exception
{
    public ClaudeApiException(string message) : base(message) { }
}

/// <summary>
/// Calls the Anthropic Messages API directly from the browser using the user's own API key.
/// Handwritten pages are sent as images; the model transcribes and grades in one pass.
/// </summary>
public sealed class ClaudeEvaluator
{
    private readonly HttpClient _http;
    public ClaudeEvaluator(HttpClient http) => _http = http;

    /// <param name="verifiedTranscript">
    /// When supplied, no images are sent: the (teacher-corrected) text is graded instead.
    /// </param>
    public async Task<EvaluationResult> EvaluateAsync(
        ClaudeSettings settings,
        QuestionSpec spec,
        IReadOnlyList<ImageData> images,
        string? verifiedTranscript = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
            throw new InvalidOperationException("Enter your Anthropic API key first.");

        var useText = !string.IsNullOrWhiteSpace(verifiedTranscript);
        if (!useText && images.Count == 0)
            throw new InvalidOperationException("Add at least one image of the handwritten answer.");

        var content = new List<object>();
        if (!useText)
        {
            foreach (var img in images)
            {
                content.Add(new
                {
                    type = "image",
                    source = new { type = "base64", media_type = img.MediaType, data = img.Base64 }
                });
            }
        }
        content.Add(new
        {
            type = "text",
            text = PromptBuilder.BuildUserText(spec, useText ? 0 : images.Count, verifiedTranscript)
        });

        var body = new
        {
            model = settings.Model,
            max_tokens = 4000,
            system = PromptBuilder.SystemPrompt,
            messages = new[] { new { role = "user", content } }
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, settings.Endpoint);
        req.Headers.Add("x-api-key", settings.ApiKey.Trim());
        req.Headers.Add("anthropic-version", "2023-06-01");
        req.Headers.Add("anthropic-dangerous-direct-browser-access", "true");
        req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        using var resp = await _http.SendAsync(req, ct);
        var text = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
            throw new ClaudeApiException($"Claude API error {(int)resp.StatusCode}: {ExtractError(text)}");

        var reply = new StringBuilder();
        using (var doc = JsonDocument.Parse(text))
        {
            if (doc.RootElement.TryGetProperty("content", out var blocks))
            {
                foreach (var block in blocks.EnumerateArray())
                {
                    if (block.TryGetProperty("type", out var t) && t.GetString() == "text")
                        reply.Append(block.GetProperty("text").GetString());
                }
            }
        }

        var result = ClaudeResponseParser.Parse(reply.ToString(), spec, $"Claude ({settings.Model})");
        if (useText) result.Transcript = verifiedTranscript!.Trim();
        return result;
    }

    private static string ExtractError(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var err) &&
                err.TryGetProperty("message", out var msg))
                return msg.GetString() ?? body;
        }
        catch (JsonException) { /* fall through */ }
        return body.Length > 300 ? body[..300] : body;
    }
}
