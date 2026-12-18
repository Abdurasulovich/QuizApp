using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Quiz.Services;

namespace Quiz.ViewModels;

[QueryProperty(nameof(SubjectId), "subjectId")]
public partial class QuizSetupViewModel : ObservableObject
{
    private static readonly int[] PresetValues = { 10, 20, 30, 50, 100 };

    private readonly IQuizService _quiz;

    [ObservableProperty] private int subjectId;
    [ObservableProperty] private string title = string.Empty;
    [ObservableProperty] private int totalQuestions;
    [ObservableProperty] private string countText = string.Empty;
    [ObservableProperty] private bool shuffle = true;
    [ObservableProperty] private string? validationMessage;

    public ObservableCollection<CountPreset> Presets { get; } = new();

    public string TotalText => $"Bu fanda {TotalQuestions} ta savol bor";
    public string CountPlaceholder => $"Hammasi ({TotalQuestions})";
    public bool HasValidation => !string.IsNullOrEmpty(ValidationMessage);

    public QuizSetupViewModel(IQuizService quiz)
    {
        _quiz = quiz;
    }

    partial void OnSubjectIdChanged(int value) => _ = LoadAsync();

    partial void OnTotalQuestionsChanged(int value)
    {
        OnPropertyChanged(nameof(TotalText));
        OnPropertyChanged(nameof(CountPlaceholder));
    }

    partial void OnValidationMessageChanged(string? value) => OnPropertyChanged(nameof(HasValidation));

    partial void OnCountTextChanged(string value)
    {
        ValidationMessage = null;
        int? n = int.TryParse(value, out var parsed) ? parsed : null;
        foreach (var p in Presets)
            p.IsSelected = p.Value is null ? string.IsNullOrWhiteSpace(value) : p.Value == n;
    }

    private async Task LoadAsync()
    {
        var subject = await _quiz.GetSubjectAsync(SubjectId);
        if (subject is null) return;

        Title = subject.Title;
        TotalQuestions = subject.QuestionCount;

        Presets.Clear();
        foreach (var v in PresetValues.Where(v => v < TotalQuestions))
            Presets.Add(new CountPreset { Label = v.ToString(), Value = v });
        Presets.Add(new CountPreset { Label = "Hammasi", Value = null, IsSelected = true });

        CountText = string.Empty;
    }

    [RelayCommand]
    private void SelectPreset(CountPreset? preset)
    {
        if (preset is null) return;
        CountText = preset.Value?.ToString() ?? string.Empty;
    }

    [RelayCommand]
    private async Task StartAsync()
    {
        int count = TotalQuestions;
        string text = CountText?.Trim() ?? string.Empty;

        if (text.Length > 0)
        {
            if (!int.TryParse(text, out count) || count < 1)
            {
                ValidationMessage = "1 dan katta butun son kiriting yoki bo'sh qoldiring.";
                return;
            }
            count = Math.Min(count, TotalQuestions);
        }

        if (TotalQuestions == 0)
        {
            ValidationMessage = "Bu fanda savollar yo'q.";
            return;
        }

        await Shell.Current.GoToAsync(
            $"quiz?subjectId={SubjectId}&count={count}&shuffle={(Shuffle ? 1 : 0)}");
    }
}

public partial class CountPreset : ObservableObject
{
    public string Label { get; init; } = string.Empty;

    /// <summary>null = all questions.</summary>
    public int? Value { get; init; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BackgroundColor), nameof(TextColor))]
    private bool isSelected;

    public Color BackgroundColor => IsSelected
        ? Color.FromArgb("#0A84FF")
        : Application.Current?.RequestedTheme == AppTheme.Dark
            ? Color.FromArgb("#2C2C2E")
            : Color.FromArgb("#E5E5EA");

    public Color TextColor => IsSelected
        ? Colors.White
        : Application.Current?.RequestedTheme == AppTheme.Dark
            ? Colors.White
            : Color.FromArgb("#1C1C1E");
}
