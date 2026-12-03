using HandwrittenEvaluator.Core.Models;
using HandwrittenEvaluator.Core.Services;

namespace HandwrittenEvaluator.Tests;

public class LocalScorerTests
{
    private const string GoodAnswer =
        "Photosynthesis is the process where plants use sunlight, water and carbon dioxide to make glucose " +
        "and release oxygen. It occurs in chloroplasts containing chlorophyll.";

    [Fact]
    public void Stem_NormalisesCommonSuffixes()
    {
        Assert.Equal(LocalScorer.Stem("plants"), LocalScorer.Stem("plant"));
        Assert.Equal(LocalScorer.Stem("stories"), LocalScorer.Stem("story"));
        Assert.Equal("convert", LocalScorer.Stem("converted"));
    }

    [Fact]
    public void Tokenize_DropsStopWordsAndPunctuation()
    {
        var tokens = LocalScorer.Tokenize("The plants, and the SUN!");
        Assert.DoesNotContain("the", tokens);
        Assert.DoesNotContain("and", tokens);
        Assert.Contains("sun", tokens);
    }

    [Fact]
    public void EmptyAnswer_ScoresZero()
    {
        var r = LocalScorer.Evaluate(SampleData.Photosynthesis(), "   ");
        Assert.Equal(0, r.MarksAwarded);
        Assert.Equal(5, r.KeyPoints.Count);
        Assert.All(r.KeyPoints, k => Assert.Equal("missing", k.Status));
    }

    [Fact]
    public void IrrelevantAnswer_ScoresZero()
    {
        var r = LocalScorer.Evaluate(SampleData.Photosynthesis(), "I like football and cricket very much");
        Assert.Equal(0, r.MarksAwarded);
    }

    [Fact]
    public void RelevantAnswer_BeatsIrrelevantAnswer()
    {
        var spec = SampleData.Photosynthesis();
        var good = LocalScorer.Evaluate(spec, GoodAnswer);
        var bad = LocalScorer.Evaluate(spec, "I like football and cricket very much");
        Assert.True(good.MarksAwarded > bad.MarksAwarded);
        Assert.InRange(good.MarksAwarded, 0, spec.MaxMarks);
    }

    [Fact]
    public void Marks_AreMultiplesOfHalf()
    {
        var r = LocalScorer.Evaluate(SampleData.Photosynthesis(), GoodAnswer);
        Assert.Equal(0, r.MarksAwarded * 2 % 1);
    }

    [Fact]
    public void LocalResult_AlwaysAsksForReview()
    {
        var r = LocalScorer.Evaluate(SampleData.Photosynthesis(), GoodAnswer);
        Assert.True(r.NeedsReview);
    }
}
