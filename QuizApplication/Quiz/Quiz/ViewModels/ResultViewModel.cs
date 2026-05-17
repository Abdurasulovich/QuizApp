using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Quiz.Services;

namespace Quiz.ViewModels;

[QueryProperty(nameof(SectionId), "sectionId")]
[QueryProperty(nameof(Correct), "correct")]
[QueryProperty(nameof(Wrong), "wrong")]
[QueryProperty(nameof(Percentage), "percentage")]
[QueryProperty(nameof(Total), "total")]
public partial class ResultViewModel : ObservableObject
{
    private readonly IProgressService _progress;

    [ObservableProperty] private int sectionId;
    [ObservableProperty] private int correct;
    [ObservableProperty] private int wrong;
    [ObservableProperty] private double percentage;
    [ObservableProperty] private double total;
    public string ResultMessage => Percentage >= 70
        ? "Ajoyib natija! 🎉"
        : Percentage >= 50
            ? "Yaxshi natija! 👍"
            : "Ko'proq mashq qiling! 💪";

    public Color ResultColor => Percentage >= 70
        ? Color.FromArgb("#4CAF50") // Green
        : Percentage >= 50
            ? Color.FromArgb("#FF9800") // Orange
            : Color.FromArgb("#F44336"); // Red

    public double Percent => Total == 0 ? 0 : (double)Correct / Total;

    public ResultViewModel(IProgressService progress)
    {
        _progress = progress;
    }

    partial void OnCorrectChanged(int value) { OnPropertyChanged(nameof(Total)); OnPropertyChanged(nameof(Percent)); }
    partial void OnWrongChanged(int value) { OnPropertyChanged(nameof(Total)); OnPropertyChanged(nameof(Percent)); }

    [RelayCommand]
    private async Task RetryAsync()
    {
        await _progress.ResetAsync(SectionId);
        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private async Task HomeAsync()
    {
        await Shell.Current.GoToAsync("//home");
    }
}
