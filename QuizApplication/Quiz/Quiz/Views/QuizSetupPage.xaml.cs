using Quiz.ViewModels;

namespace Quiz.Views;

public partial class QuizSetupPage : ContentPage
{
    public QuizSetupPage(QuizSetupViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
