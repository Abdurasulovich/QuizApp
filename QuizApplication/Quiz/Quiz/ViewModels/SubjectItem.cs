using Quiz.Models;

namespace Quiz.ViewModels;

public class SubjectItem
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public int QuestionCount { get; init; }
    public TestResult? LastResult { get; init; }

    public string CountText => $"{QuestionCount} ta savol";

    public string LastResultText => LastResult is null
        ? "Hali topshirilmagan"
        : $"Oxirgi natija: {LastResult.Percentage:F0}% · {LastResult.FinishedAt:dd.MM.yyyy}";

    public Color LastResultColor => LastResult is null
        ? Color.FromArgb("#8E8E93")
        : ResultItem.ColorFor(LastResult.Percentage);

    public static SubjectItem From(Subject s, TestResult? last) => new()
    {
        Id = s.Id,
        Title = s.Title,
        QuestionCount = s.QuestionCount,
        LastResult = last
    };
}
