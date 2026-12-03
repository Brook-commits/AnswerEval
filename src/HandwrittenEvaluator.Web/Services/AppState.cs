using HandwrittenEvaluator.Core.Models;

namespace HandwrittenEvaluator.Web.Services;

/// <summary>In-memory state shared by all pages (lives until the tab is closed).</summary>
public sealed class AppState
{
    public ClaudeSettings Settings { get; } = new();
    public bool SettingsLoaded { get; set; }
    public QuestionSpec Question { get; set; } = SampleData.Photosynthesis();
    public List<EvaluationResult> History { get; } = new();

    public void Add(EvaluationResult r) => History.Insert(0, r);
    public void Remove(EvaluationResult r) => History.Remove(r);
    public void Clear() => History.Clear();
}
