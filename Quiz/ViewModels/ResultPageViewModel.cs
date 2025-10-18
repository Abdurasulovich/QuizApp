/*using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Quiz.Services;
using System.Threading.Tasks;

namespace Quiz.ViewModels;

[QueryProperty(nameof(SubjectName), "SubjectName")]
[QueryProperty(nameof(TotalQuestions), "TotalQuestions")]
[QueryProperty(nameof(CorrectAnswers), "CorrectAnswers")]
[QueryProperty(nameof(WrongAnswers), "WrongAnswers")]
[QueryProperty(nameof(Percentage), "Percentage")]
public partial class ResultPageViewModel : ObservableObject
{
    private DatabaseService databaseService;
    [ObservableProperty]
    private string subjectName;

    [ObservableProperty]
    private int totalQuestions;

    [ObservableProperty]
    private int correctAnswers;

    [ObservableProperty]
    private int wrongAnswers;

    [ObservableProperty]
    private double percentage;
    public ResultPageViewModel(DatabaseService db)
    {
        databaseService = db;
        OnPageAppear();
    }
    private async void OnPageAppear()
    {
        var subject = await databaseService.GetSubjectByNameAsync("Mintaqaviy iqtisodiyot");
        var quizResult = await databaseService.GetQuizResultsBySubjectAsync(subject.Id);
        TotalQuestions = quizResult.Count;
        Percentage = quizResult.Percentage;

    }
    public string ResultMessage => Percentage >= 70
        ? "Ajoyib natija! 🎉"
        : Percentage >= 50
            ? "Yaxshi natija! 👍"
            : "Ko'proq mashq qiling! 💪";

    public Color ResultColor => Percentage >= 70
        ? Colors.Green
        : Percentage >= 50
            ? Colors.Orange
            : Colors.Red;

    partial void OnPercentageChanged(double value)
    {
        OnPropertyChanged(nameof(ResultMessage));
        OnPropertyChanged(nameof(ResultColor));
    }

    [RelayCommand]
    private async Task BackToHome()
    {
        try
        {
            // MainPage ga qaytish
            await Shell.Current.GoToAsync("//MainPage");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error navigating to MainPage: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task RetakeQuiz()
    {
        try
        {
            // Orqaga qaytish (QuestionPage ga)
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error navigating back: {ex.Message}");
        }
    }
}*/


using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Quiz.Services;

namespace Quiz.ViewModels;

[QueryProperty(nameof(SubjectId), "SubjectId")]
[QueryProperty(nameof(SubjectName), "SubjectName")]
[QueryProperty(nameof(TotalQuestions), "TotalQuestions")]
[QueryProperty(nameof(CorrectAnswers), "CorrectAnswers")]
[QueryProperty(nameof(WrongAnswers), "WrongAnswers")]
[QueryProperty(nameof(Percentage), "Percentage")]
public partial class ResultPageViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;

    [ObservableProperty]
    private int subjectId;

    [ObservableProperty]
    private string subjectName;

    [ObservableProperty]
    private int totalQuestions;

    [ObservableProperty]
    private int correctAnswers;

    [ObservableProperty]
    private int wrongAnswers;

    [ObservableProperty]
    private double percentage;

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

    public ResultPageViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    partial void OnPercentageChanged(double value)
    {
        OnPropertyChanged(nameof(ResultMessage));
        OnPropertyChanged(nameof(ResultColor));
    }

    [RelayCommand]
    private async Task BackToHome()
    {
        try
        {
            // MainPage ga qaytish
            await Shell.Current.GoToAsync("//MainPage");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error navigating to MainPage: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task RetakeQuiz()
    {
        try
        {
            // Yana bir bor test topshirish uchun QuestionPage ga o'tish
            var navigationParameter = new Dictionary<string, object>
            {
                { "SubjectId", SubjectId },
                { "SubjectName", SubjectName }
            };

            // Avval ResultPage ni yopamiz, keyin QuestionPage ga o'tamiz
            await Shell.Current.GoToAsync("..", true); // Orqaga
            await Shell.Current.GoToAsync($"QuestionPage", navigationParameter);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error retaking quiz: {ex.Message}");
        }
    }
}
