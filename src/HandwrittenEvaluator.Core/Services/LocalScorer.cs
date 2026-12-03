using System.Text.RegularExpressions;
using HandwrittenEvaluator.Core.Models;

namespace HandwrittenEvaluator.Core.Services;

/// <summary>
/// Offline, dependency-free evaluator for typed/transcribed answers.
/// Combines key-point coverage (stemmed keyword overlap) with TF cosine similarity to the model answer.
/// It is deliberately simple and transparent, so use it as a fast first pass, not a final judge.
/// </summary>
public static class LocalScorer
{
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "a","an","and","are","as","at","be","been","but","by","can","do","does","for","from","had","has","have",
        "he","her","his","how","i","if","in","into","is","it","its","of","on","or","our","she","so","than","that",
        "the","their","them","then","there","these","they","this","those","to","was","we","were","what","when",
        "where","which","while","who","will","with","would","you","your","also","such","very","more","most"
    };

    private static readonly string[] Suffixes =
        { "ations", "ation", "ingly", "ings", "ing", "edly", "ed", "es", "ly", "s" };

    public static IReadOnlyList<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        foreach (Match m in Regex.Matches(text.ToLowerInvariant(), "[a-z0-9]+"))
        {
            var w = m.Value;
            if (StopWords.Contains(w)) continue;
            if (w.Length < 2 && !char.IsDigit(w[0])) continue;
            tokens.Add(Stem(w));
        }
        return tokens;
    }

    public static string Stem(string w)
    {
        if (w.Length <= 3) return w;
        if (w.EndsWith("ies") && w.Length > 4) return w[..^3] + "y";
        foreach (var suf in Suffixes)
        {
            if (w.EndsWith(suf) && w.Length - suf.Length >= 3)
                return w[..^suf.Length];
        }
        return w;
    }

    public static double Cosine(IEnumerable<string> a, IEnumerable<string> b)
    {
        var fa = a.GroupBy(x => x).ToDictionary(g => g.Key, g => 1 + Math.Log(g.Count()));
        var fb = b.GroupBy(x => x).ToDictionary(g => g.Key, g => 1 + Math.Log(g.Count()));
        if (fa.Count == 0 || fb.Count == 0) return 0;
        var dot = fa.Where(kv => fb.ContainsKey(kv.Key)).Sum(kv => kv.Value * fb[kv.Key]);
        var na = Math.Sqrt(fa.Values.Sum(v => v * v));
        var nb = Math.Sqrt(fb.Values.Sum(v => v * v));
        return na * nb == 0 ? 0 : dot / (na * nb);
    }

    public static EvaluationResult Evaluate(QuestionSpec spec, string answer)
    {
        var result = new EvaluationResult
        {
            Question = spec.Question,
            Engine = "Local keyword scorer (offline)",
            MaxMarks = spec.MaxMarks,
            Transcript = answer.Trim(),
            Confidence = 0.5,
            NeedsReview = true
        };
        result.Notes.Add("Keyword-based scoring cannot judge reasoning or wording. Review before finalising.");

        var answerTokens = Tokenize(answer);
        if (answerTokens.Count == 0)
        {
            result.Feedback = "No answer text was provided, so no marks were awarded.";
            foreach (var p in spec.KeyPoints)
                result.KeyPoints.Add(new KeyPointResult { Point = p, Status = "missing" });
            return result;
        }

        var (full, partial) = spec.Strictness switch
        {
            Strictness.Lenient => (0.6, 0.3),
            Strictness.Strict => (0.9, 0.55),
            _ => (0.75, 0.4)
        };

        var answerSet = new HashSet<string>(answerTokens);
        foreach (var point in spec.KeyPoints)
        {
            var pts = Tokenize(point).Distinct().ToList();
            var coverage = pts.Count == 0 ? 0 : pts.Count(answerSet.Contains) / (double)pts.Count;
            var kp = new KeyPointResult { Point = point };
            if (coverage >= full) { kp.Status = "covered"; kp.Credit = 1; }
            else if (coverage >= partial) { kp.Status = "partial"; kp.Credit = 0.5; }
            else { kp.Status = "missing"; kp.Credit = 0; }
            kp.Evidence = pts.Count == 0 ? "" : $"{pts.Count(answerSet.Contains)}/{pts.Count} key terms found";
            result.KeyPoints.Add(kp);
        }

        var similarity = string.IsNullOrWhiteSpace(spec.ModelAnswer)
            ? 0
            : Cosine(Tokenize(spec.ModelAnswer), answerTokens);
        var simScore = Math.Min(1, similarity / 0.6);

        double score;
        if (result.KeyPoints.Count > 0)
            score = 0.75 * result.KeyPoints.Average(k => k.Credit) + 0.25 * simScore;
        else
            score = simScore;

        if (answerTokens.Count < 5) score *= 0.5;

        result.MarksAwarded = EvaluationResponseParser.RoundToHalf(Math.Clamp(score, 0, 1) * spec.MaxMarks);
        result.Confidence = Math.Round(Math.Clamp(0.35 + Math.Min(answerTokens.Count, 60) / 200.0, 0, 0.65), 2);

        result.Strengths = result.KeyPoints.Where(k => k.Status == "covered").Select(k => k.Point).ToList();
        result.Improvements = result.KeyPoints.Where(k => k.Status != "covered")
            .Select(k => (k.Status == "partial" ? "Develop: " : "Missing: ") + k.Point).ToList();
        result.Feedback = result.Improvements.Count == 0
            ? "The answer addresses every key point in the marking scheme."
            : $"The answer covers {result.Strengths.Count} of {result.KeyPoints.Count} key points. See the improvement list for what to add.";
        return result;
    }
}
