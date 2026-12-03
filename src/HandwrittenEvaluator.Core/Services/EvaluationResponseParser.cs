using System.Text.Json;
using System.Text.Json.Serialization;
using HandwrittenEvaluator.Core.Models;

namespace HandwrittenEvaluator.Core.Services;

/// <summary>Turns the model's JSON reply into a validated <see cref="EvaluationResult"/>.</summary>
public static class EvaluationResponseParser
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static string ExtractJson(string raw)
    {
        var start = raw.IndexOf('{');
        var end = raw.LastIndexOf('}');
        if (start < 0 || end <= start)
            throw new FormatException("The AI reply did not contain a JSON object.");
        return raw[start..(end + 1)];
    }

    public static double RoundToHalf(double value) =>
        Math.Round(value * 2, MidpointRounding.AwayFromZero) / 2;

    public static EvaluationResult Parse(string raw, QuestionSpec spec, string engine)
    {
        Dto dto;
        try
        {
            dto = JsonSerializer.Deserialize<Dto>(ExtractJson(raw), Options)
                  ?? throw new FormatException("Empty AI reply.");
        }
        catch (JsonException ex)
        {
            throw new FormatException("The AI reply was not valid JSON: " + ex.Message, ex);
        }

        var max = spec.MaxMarks;
        var result = new EvaluationResult
        {
            Question = spec.Question,
            Engine = engine,
            MaxMarks = max,
            Transcript = dto.Transcript?.Trim() ?? "",
            MarksAwarded = RoundToHalf(Math.Clamp(dto.MarksAwarded, 0, max)),
            Confidence = Math.Clamp(dto.Confidence, 0, 1),
            Feedback = dto.Feedback?.Trim() ?? "",
            Strengths = Clean(dto.Strengths),
            Improvements = Clean(dto.Improvements),
            IllegibleParts = Clean(dto.IllegibleParts),
            IntegrityFlags = Clean(dto.IntegrityFlags)
        };

        foreach (var kp in dto.KeyPoints ?? new List<KpDto>())
        {
            var credit = Math.Clamp(kp.Credit, 0, 1);
            var status = (kp.Status ?? "").Trim().ToLowerInvariant();
            if (status is not ("covered" or "partial" or "missing"))
                status = credit >= 0.75 ? "covered" : credit > 0 ? "partial" : "missing";
            result.KeyPoints.Add(new KeyPointResult
            {
                Point = kp.Point ?? "",
                Status = status,
                Credit = credit,
                Evidence = kp.Evidence ?? ""
            });
        }

        result.NeedsReview = result.Confidence < 0.7
                             || result.IllegibleParts.Count > 0
                             || result.IntegrityFlags.Count > 0;
        return result;
    }

    private static List<string> Clean(List<string>? items) =>
        (items ?? new List<string>()).Select(s => s?.Trim() ?? "").Where(s => s.Length > 0).ToList();

    private sealed class Dto
    {
        [JsonPropertyName("transcript")] public string? Transcript { get; set; }
        [JsonPropertyName("marks_awarded")] public double MarksAwarded { get; set; }
        [JsonPropertyName("confidence")] public double Confidence { get; set; }
        [JsonPropertyName("key_points")] public List<KpDto>? KeyPoints { get; set; }
        [JsonPropertyName("strengths")] public List<string>? Strengths { get; set; }
        [JsonPropertyName("improvements")] public List<string>? Improvements { get; set; }
        [JsonPropertyName("feedback")] public string? Feedback { get; set; }
        [JsonPropertyName("illegible_parts")] public List<string>? IllegibleParts { get; set; }
        [JsonPropertyName("integrity_flags")] public List<string>? IntegrityFlags { get; set; }
    }

    private sealed class KpDto
    {
        [JsonPropertyName("point")] public string? Point { get; set; }
        [JsonPropertyName("status")] public string? Status { get; set; }
        [JsonPropertyName("credit")] public double Credit { get; set; }
        [JsonPropertyName("evidence")] public string? Evidence { get; set; }
    }
}
