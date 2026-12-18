using Quiz.Models;

namespace Quiz.ViewModels;

/// <summary>One row in the results history.</summary>
public class ResultItem
{
    public TestResult Result { get; }

    public ResultItem(TestResult result) => Result = result;

    public int Id => Result.Id;
    public string Title => Result.SubjectTitle;
    public string DateText => Result.FinishedAt.ToString("dd.MM.yyyy HH:mm");
    public string ScoreText => $"✅ {Result.CorrectCount}  ❌ {Result.WrongCount}" +
                               (Result.UnansweredCount > 0 ? $"  ⏭ {Result.UnansweredCount}" : "") +
                               $"  · {Result.TotalQuestions} ta savol · {FormatDuration(Result.FinishedAt - Result.StartedAt)}";
    public string PercentText => $"{Result.Percentage:F0}%";
    public Color PercentColor => ColorFor(Result.Percentage);

    public static Color ColorFor(double percentage) => percentage >= 70
        ? Color.FromArgb("#34C759")
        : percentage >= 50
            ? Color.FromArgb("#FF9500")
            : Color.FromArgb("#FF3B30");

    public static string FormatDuration(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        return t.TotalHours >= 1
            ? $"{(int)t.TotalHours} soat {t.Minutes} daq"
            : $"{t.Minutes} daq {t.Seconds} son";
    }
}
