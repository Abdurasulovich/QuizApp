using CommunityToolkit.Mvvm.ComponentModel;

namespace Quiz.ViewModels.Models;

public partial class Question : ObservableObject
{
    [ObservableProperty]
    private int id;

    [ObservableProperty]
    private string text;

    [ObservableProperty]
    private string optionA;

    [ObservableProperty]
    private string optionB;

    [ObservableProperty]
    private string optionC;

    [ObservableProperty]
    private string optionD;

    [ObservableProperty]
    private string correctAnswer;

    [ObservableProperty]
    private bool isOptionASelected = false;

    [ObservableProperty]
    private bool isOptionBSelected = false;

    [ObservableProperty]
    private bool isOptionCSelected = false;

    [ObservableProperty]
    private bool isOptionDSelected = false;

    [ObservableProperty]
    private string optionABgColor;

    [ObservableProperty]
    private string optionBBgColor;

    [ObservableProperty]
    private string optionCBgColor;

    [ObservableProperty]
    private string optionDBgColor;

    [ObservableProperty]
    private QuestionStatus status = QuestionStatus.NotAnswered;

    [ObservableProperty]
    private string userAnswer;

    [ObservableProperty]
    private bool isAnswered = false;

    public bool IsCorrect => !string.IsNullOrEmpty(UserAnswer) && UserAnswer == CorrectAnswer;
}
