namespace HandwrittenEvaluator.Core.Models;

public sealed class KeyPointResult
{
    public string Point { get; set; } = "";
    /// <summary>covered | partial | missing</summary>
    public string Status { get; set; } = "missing";
    /// <summary>Fraction of the point's credit earned (0..1).</summary>
    public double Credit { get; set; }
    public string Evidence { get; set; } = "";
}

public sealed class EvaluationResult
{
    public string StudentName { get; set; } = "";
    public string Question { get; set; } = "";
    public string Engine { get; set; } = "";
    public string Transcript { get; set; } = "";
    public double MaxMarks { get; set; }
    public double MarksAwarded { get; set; }

    private double? _teacherMarks;
    /// <summary>Optional human override. Always wins over the AI mark.</summary>
    public double? TeacherMarks
    {
        get => _teacherMarks;
        set => _teacherMarks = value is null ? null : Math.Clamp(value.Value, 0, MaxMarks);
    }

    public double FinalMarks => TeacherMarks ?? MarksAwarded;
    public double Percentage => MaxMarks <= 0 ? 0 : Math.Round(FinalMarks / MaxMarks * 100, 1);

    public double Confidence { get; set; }
    public bool NeedsReview { get; set; }
    public string Feedback { get; set; } = "";
    public List<KeyPointResult> KeyPoints { get; set; } = new();
    public List<string> Strengths { get; set; } = new();
    public List<string> Improvements { get; set; } = new();
    public List<string> IllegibleParts { get; set; } = new();
    /// <summary>Attempts by the student to manipulate the grader, or other integrity concerns.</summary>
    public List<string> IntegrityFlags { get; set; } = new();
    public List<string> Notes { get; set; } = new();
    public DateTimeOffset EvaluatedAt { get; set; } = DateTimeOffset.Now;
}
