using System.Net;
using System.Text;
using System.Text.Json;
using HandwrittenEvaluator.Core.Models;
using HandwrittenEvaluator.Core.Services;

namespace HandwrittenEvaluator.Tests;

public class GeminiEvaluatorTests
{
    private const string Reply = """
        {"transcript":"written answer","marks_awarded":8,"confidence":0.9}
        """;

    [Fact]
    public async Task EvaluateAsync_SendsGeminiImageRequestAndParsesReply()
    {
        var handler = new StubHandler("""
            {"candidates":[{"content":{"parts":[{"text":"{"},{"text":"\"transcript\":\"written answer\",\"marks_awarded\":8,\"confidence\":0.9}"}]}}]}
            """);
        var evaluator = new GeminiEvaluator(new HttpClient(handler));
        var settings = new GeminiSettings { ApiKey = " test-key " };
        var spec = new QuestionSpec { Question = "Q", MaxMarks = 10, ModelAnswer = "A" };
        var image = new ImageData { MediaType = "image/jpeg", Base64 = "aW1hZ2U=" };

        var result = await evaluator.EvaluateAsync(settings, spec, new[] { image });

        Assert.Equal("https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent", handler.RequestUri);
        Assert.Equal("test-key", handler.ApiKey);
        Assert.Equal("Gemini (gemini-2.5-flash)", result.Engine);
        Assert.Equal("written answer", result.Transcript);
        Assert.Equal(8, result.MarksAwarded);

        using var request = JsonDocument.Parse(handler.RequestBody!);
        var root = request.RootElement;
        Assert.Equal(PromptBuilder.SystemPrompt, root.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString());
        var parts = root.GetProperty("contents")[0].GetProperty("parts");
        Assert.Equal("image/jpeg", parts[0].GetProperty("inlineData").GetProperty("mimeType").GetString());
        Assert.Equal("aW1hZ2U=", parts[0].GetProperty("inlineData").GetProperty("data").GetString());
        Assert.Equal("application/json", root.GetProperty("generationConfig").GetProperty("responseMimeType").GetString());
    }

    [Fact]
    public async Task EvaluateAsync_TextOnlyUsesVerifiedTranscript()
    {
        var response = """
            {"candidates":[{"content":{"parts":[{"text":REPLY_PLACEHOLDER}]}}]}
            """.Replace("REPLY_PLACEHOLDER", JsonSerializer.Serialize(Reply));
        var handler = new StubHandler(response);
        var evaluator = new GeminiEvaluator(new HttpClient(handler));
        var spec = new QuestionSpec { Question = "Q", MaxMarks = 10, ModelAnswer = "A" };

        var result = await evaluator.EvaluateAsync(
            new GeminiSettings { ApiKey = "key" },
            spec,
            Array.Empty<ImageData>(),
            "  teacher corrected text  ");

        Assert.Equal("teacher corrected text", result.Transcript);
        using var request = JsonDocument.Parse(handler.RequestBody!);
        var parts = request.RootElement.GetProperty("contents")[0].GetProperty("parts");
        Assert.Equal(1, parts.GetArrayLength());
        Assert.Contains("teacher corrected text", parts[0].GetProperty("text").GetString());
    }

    private sealed class StubHandler(string responseBody) : HttpMessageHandler
    {
        public string? RequestUri { get; private set; }
        public string? ApiKey { get; private set; }
        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri?.ToString();
            ApiKey = request.Headers.GetValues("x-goog-api-key").Single();
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
            };
        }
    }
}
