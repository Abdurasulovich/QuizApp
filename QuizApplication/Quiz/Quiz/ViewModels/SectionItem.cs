using Quiz.Models;

namespace Quiz.ViewModels;

public class SectionItem
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public int TotalQuestions { get; init; }
    public int LastQuestionIndex { get; init; }
    public int CorrectCount { get; init; }
    public int WrongCount { get; init; }
    public bool IsCompleted { get; init; }
    public bool HasProgress { get; init; }

    public string ProgressText =>
        IsCompleted
            ? $"Tugatildi · ✅ {CorrectCount} / ❌ {WrongCount}"
            : HasProgress
                ? $"Davom etmoqda · {LastQuestionIndex + 1}/{TotalQuestions} · ✅ {CorrectCount} ❌ {WrongCount}"
                : "Boshlanmagan";

    public static SectionItem From(QuizSection s, int totalQuestions) => new()
    {
        Id = s.Id,
        Title = s.Title,
        TotalQuestions = totalQuestions,
        LastQuestionIndex = s.Progress?.LastQuestionIndex ?? 0,
        CorrectCount = s.Progress?.CorrectCount ?? 0,
        WrongCount = s.Progress?.WrongCount ?? 0,
        IsCompleted = s.Progress?.IsCompleted ?? false,
        HasProgress = s.Progress is not null
    };
}
