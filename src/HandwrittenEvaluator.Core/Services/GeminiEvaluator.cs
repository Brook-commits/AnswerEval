using System.Text;
using System.Text.Json;
using HandwrittenEvaluator.Core.Models;

namespace HandwrittenEvaluator.Core.Services;

public sealed class GeminiApiException : Exception
{
    public GeminiApiException(string message) : base(message) { }
}

/// <summary>
/// Calls the Gemini generateContent API directly from the browser using the user's own API key.
/// Handwritten pages are sent as images; the model transcribes and grades in one pass.
/// </summary>
public sealed class GeminiEvaluator
{
    private const string ApiEndpoint = "https://generativelanguage.googleapis.com/v1beta/models/";
    private readonly HttpClient _http;

    public GeminiEvaluator(HttpClient http) => _http = http;

    /// <param name="verifiedTranscript">
    /// When supplied, no images are sent: the (teacher-corrected) text is graded instead.
    /// </param>
    public async Task<EvaluationResult> EvaluateAsync(
        GeminiSettings settings,
        QuestionSpec spec,
        IReadOnlyList<ImageData> images,
        string? verifiedTranscript = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
            throw new InvalidOperationException("Enter your Gemini API key first.");

        var useText = !string.IsNullOrWhiteSpace(verifiedTranscript);
        if (!useText && images.Count == 0)
            throw new InvalidOperationException("Add at least one image of the handwritten answer.");

        var parts = new List<object>();
        if (!useText)
        {
            foreach (var img in images)
            {
                parts.Add(new
                {
                    inlineData = new { mimeType = img.MediaType, data = img.Base64 }
                });
            }
        }
        parts.Add(new
        {
            text = PromptBuilder.BuildUserText(spec, useText ? 0 : images.Count, verifiedTranscript)
        });

        var body = new
        {
            systemInstruction = new { parts = new[] { new { text = PromptBuilder.SystemPrompt } } },
            contents = new[] { new { role = "user", parts } },
            generationConfig = new { responseMimeType = "application/json" }
        };

        var uri = $"{ApiEndpoint}{Uri.EscapeDataString(settings.Model)}:generateContent";
        using var req = new HttpRequestMessage(HttpMethod.Post, uri);
        req.Headers.Add("x-goog-api-key", settings.ApiKey.Trim());
        req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        using var resp = await _http.SendAsync(req, ct);
        var responseText = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
            throw new GeminiApiException($"Gemini API error {(int)resp.StatusCode}: {ExtractError(responseText)}");

        var reply = new StringBuilder();
        using (var doc = JsonDocument.Parse(responseText))
        {
            if (doc.RootElement.TryGetProperty("candidates", out var candidates) &&
                candidates.GetArrayLength() > 0 &&
                candidates[0].TryGetProperty("content", out var content) &&
                content.TryGetProperty("parts", out var responseParts))
            {
                foreach (var part in responseParts.EnumerateArray())
                {
                    if (part.TryGetProperty("text", out var text))
                        reply.Append(text.GetString());
                }
            }
        }

        if (reply.Length == 0)
            throw new FormatException("Gemini returned no text. Check the prompt and API response details.");

        var result = EvaluationResponseParser.Parse(reply.ToString(), spec, $"Gemini ({settings.Model})");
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
        catch (JsonException) { }
        return body.Length > 300 ? body[..300] : body;
    }
}
