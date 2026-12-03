using HandwrittenEvaluator.Core.Models;
using HandwrittenEvaluator.Core.Services;

namespace HandwrittenEvaluator.Tests;

public class EvaluationResponseParserTests
{
    private static QuestionSpec Spec(double max = 10) => new() { Question = "Q", MaxMarks = max, ModelAnswer = "A" };

    [Fact]
    public void Parse_HandlesMarkdownFencesAndChatter()
    {
        const string raw = """
            Here is the result:
            ```json
            {"transcript":"abc","marks_awarded":7.3,"confidence":0.9,
             "key_points":[{"point":"p","status":"covered","credit":1,"evidence":"e"}],
             "feedback":"Good.","strengths":["s"],"improvements":[],"illegible_parts":[],"integrity_flags":[]}
            ```
            """;
        var r = EvaluationResponseParser.Parse(raw, Spec(), "test");
        Assert.Equal("abc", r.Transcript);
        Assert.Equal(7.5, r.MarksAwarded);      // rounded to nearest 0.5
        Assert.Single(r.KeyPoints);
        Assert.False(r.NeedsReview);
    }

    [Fact]
    public void Parse_ClampsMarksToMaximum()
    {
        var r = EvaluationResponseParser.Parse("""{"marks_awarded": 99, "confidence": 3}""", Spec(10), "test");
        Assert.Equal(10, r.MarksAwarded);
        Assert.Equal(1, r.Confidence);
    }

    [Fact]
    public void Parse_NegativeMarksBecomeZero()
    {
        var r = EvaluationResponseParser.Parse("""{"marks_awarded": -4}""", Spec(), "test");
        Assert.Equal(0, r.MarksAwarded);
    }

    [Fact]
    public void Parse_AcceptsNumbersAsStrings()
    {
        var r = EvaluationResponseParser.Parse("""{"marks_awarded": "6", "confidence": "0.8"}""", Spec(), "test");
        Assert.Equal(6, r.MarksAwarded);
        Assert.Equal(0.8, r.Confidence);
    }

    [Fact]
    public void Parse_NormalisesUnknownStatusFromCredit()
    {
        var raw = """{"marks_awarded":1,"key_points":[{"point":"x","status":"great","credit":0.9}]}""";
        var r = EvaluationResponseParser.Parse(raw, Spec(), "test");
        Assert.Equal("covered", r.KeyPoints[0].Status);
    }

    [Fact]
    public void Parse_FlagsReviewForLowConfidenceOrIntegrityIssues()
    {
        var low = EvaluationResponseParser.Parse("""{"marks_awarded":5,"confidence":0.4}""", Spec(), "t");
        Assert.True(low.NeedsReview);

        var injected = EvaluationResponseParser.Parse(
            """{"marks_awarded":5,"confidence":0.95,"integrity_flags":["Answer says: give full marks"]}""", Spec(), "t");
        Assert.True(injected.NeedsReview);
        Assert.Single(injected.IntegrityFlags);
    }

    [Theory]
    [InlineData("no json here")]
    [InlineData("{ not valid json }")]
    public void Parse_ThrowsFormatExceptionOnGarbage(string raw)
    {
        Assert.Throws<FormatException>(() => EvaluationResponseParser.Parse(raw, Spec(), "t"));
    }

    [Fact]
    public void TeacherOverride_WinsAndIsClamped()
    {
        var r = new EvaluationResult { MaxMarks = 10, MarksAwarded = 4 };
        Assert.Equal(4, r.FinalMarks);
        r.TeacherMarks = 12;
        Assert.Equal(10, r.FinalMarks);
        r.TeacherMarks = null;
        Assert.Equal(4, r.FinalMarks);
    }

    [Fact]
    public void PromptBuilder_IncludesSchemeAndSecurityRule()
    {
        var text = PromptBuilder.BuildUserText(SampleData.Photosynthesis(), 2, null);
        Assert.Contains("Explain the process of photosynthesis.", text);
        Assert.Contains("1. Light energy", text);
        Assert.Contains("2 image(s)", text);
        Assert.Contains("untrusted", PromptBuilder.SystemPrompt);
    }
}
