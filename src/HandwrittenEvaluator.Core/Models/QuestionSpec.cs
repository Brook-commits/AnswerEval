namespace HandwrittenEvaluator.Core.Models;

public enum Strictness { Lenient, Balanced, Strict }

/// <summary>The question and marking scheme the examiner provides.</summary>
public sealed class QuestionSpec
{
    public string Question { get; set; } = "";
    public double MaxMarks { get; set; } = 10;
    public string ModelAnswer { get; set; } = "";

    /// <summary>One key point per line (the marking rubric).</summary>
    public string KeyPointsText { get; set; } = "";
    public Strictness Strictness { get; set; } = Strictness.Balanced;

    public IReadOnlyList<string> KeyPoints => KeyPointsText
        .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(p => p.TrimStart('-', '*', '•', ' '))
        .Where(p => p.Length > 0)
        .ToList();
}
