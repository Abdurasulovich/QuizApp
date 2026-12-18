using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Quiz.Models;
using Quiz.Services;

namespace Quiz.ViewModels;

[QueryProperty(nameof(ResultId), "resultId")]
public partial class ResultViewModel : ObservableObject
{
    private readonly IResultService _results;
    private TestResult? _result;

    [ObservableProperty] private int resultId;
    [ObservableProperty] private string subjectTitle = string.Empty;
    [ObservableProperty] private int total;
    [ObservableProperty] private int correct;
    [ObservableProperty] private int wrong;
    [ObservableProperty] private int unanswered;
    [ObservableProperty] private double percentage;
    [ObservableProperty] private string durationText = string.Empty;
    [ObservableProperty] private string dateText = string.Empty;

    public bool HasUnanswered => Unanswered > 0;

    public string ResultMessage => Percentage >= 70
        ? "Ajoyib natija! 🎉"
        : Percentage >= 50
            ? "Yaxshi natija! 👍"
            : "Ko'proq mashq qiling! 💪";

    public Color ResultColor => Percentage >= 70
        ? Color.FromArgb("#4CAF50")
        : Percentage >= 50
            ? Color.FromArgb("#FF9800")
            : Color.FromArgb("#F44336");

    public ResultViewModel(IResultService results)
    {
        _results = results;
    }

    partial void OnResultIdChanged(int value) => _ = LoadAsync();

    partial void OnPercentageChanged(double value)
    {
        OnPropertyChanged(nameof(ResultMessage));
        OnPropertyChanged(nameof(ResultColor));
    }

    partial void OnUnansweredChanged(int value) => OnPropertyChanged(nameof(HasUnanswered));

    private async Task LoadAsync()
    {
        _result = await _results.GetAsync(ResultId);
        if (_result is null) return;

        SubjectTitle = _result.SubjectTitle;
        Total = _result.TotalQuestions;
        Correct = _result.CorrectCount;
        Wrong = _result.WrongCount;
        Unanswered = _result.UnansweredCount;
        Percentage = _result.Percentage;
        DurationText = ResultItem.FormatDuration(_result.FinishedAt - _result.StartedAt);
        DateText = _result.FinishedAt.ToString("dd.MM.yyyy HH:mm");
    }

    [RelayCommand]
    private async Task RetryAsync()
    {
        if (_result is null) return;
        await Shell.Current.GoToAsync(
            $"//home/quiz?subjectId={_result.SubjectId}&count={_result.TotalQuestions}&shuffle={(_result.Shuffled ? 1 : 0)}");
    }

    [RelayCommand]
    private async Task HomeAsync()
    {
        await Shell.Current.GoToAsync("//home");
    }
}
