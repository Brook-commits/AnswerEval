using HandwrittenEvaluator.Core.Models;
using HandwrittenEvaluator.Core.Services;

namespace HandwrittenEvaluator.Tests;

public class CsvExporterTests
{
    [Fact]
    public void Field_EscapesQuotes()
    {
        Assert.Equal("\"say \"\"hi\"\"\"", CsvExporter.Field("say \"hi\""));
    }

    [Theory]
    [InlineData("=SUM(A1:A9)")]
    [InlineData("+cmd|' /C calc'!A0")]
    [InlineData("@HYPERLINK(\"x\")")]
    [InlineData("-2+3")]
    public void Field_NeutralisesFormulaInjection(string value)
    {
        Assert.StartsWith("\"'", CsvExporter.Field(value));
    }

    [Fact]
    public void ToCsv_HasHeaderAndOneRowPerResult()
    {
        var results = new[]
        {
            new EvaluationResult { StudentName = "A", MaxMarks = 10, MarksAwarded = 7.5, Feedback = "ok, good" },
            new EvaluationResult { StudentName = "B", MaxMarks = 10, MarksAwarded = 3 }
        };
        var lines = CsvExporter.ToCsv(results).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(3, lines.Length);
        Assert.StartsWith("Student,Question", lines[0]);
        Assert.Contains("7.5", lines[1]);
        Assert.Contains("\"ok, good\"", lines[1]);
    }
}
