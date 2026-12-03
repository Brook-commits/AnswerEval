using System.Globalization;
using System.Text;
using HandwrittenEvaluator.Core.Models;

namespace HandwrittenEvaluator.Core.Services;

public static class CsvExporter
{
    private static readonly char[] FormulaStarts = { '=', '+', '-', '@', '\t', '\r' };

    /// <summary>Quotes a value and neutralises spreadsheet formula injection (transcripts are untrusted).</summary>
    public static string Field(string? value)
    {
        var s = value ?? "";
        if (s.Length > 0 && Array.IndexOf(FormulaStarts, s[0]) >= 0) s = "'" + s;
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    private static string Num(double d) => d.ToString("0.##", CultureInfo.InvariantCulture);

    public static string ToCsv(IEnumerable<EvaluationResult> results)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Student,Question,Engine,Marks,MaxMarks,Percent,Confidence,NeedsReview,TeacherOverride,Feedback,Transcript,EvaluatedAt");
        foreach (var r in results)
        {
            sb.Append(Field(r.StudentName)).Append(',')
              .Append(Field(r.Question)).Append(',')
              .Append(Field(r.Engine)).Append(',')
              .Append(Num(r.FinalMarks)).Append(',')
              .Append(Num(r.MaxMarks)).Append(',')
              .Append(Num(r.Percentage)).Append(',')
              .Append(Num(r.Confidence)).Append(',')
              .Append(r.NeedsReview ? "yes" : "no").Append(',')
              .Append(r.TeacherMarks is null ? "no" : "yes").Append(',')
              .Append(Field(r.Feedback)).Append(',')
              .Append(Field(r.Transcript)).Append(',')
              .Append(Field(r.EvaluatedAt.ToString("u", CultureInfo.InvariantCulture)))
              .AppendLine();
        }
        return sb.ToString();
    }
}
