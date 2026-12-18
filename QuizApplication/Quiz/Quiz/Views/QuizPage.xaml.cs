using Quiz.ViewModels;

namespace Quiz.Views;

public partial class QuizPage : ContentPage
{
    private readonly QuizViewModel _vm;

    public QuizPage(QuizViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
        _vm.RequestScrollToNav += OnRequestScrollToNav;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.InitializeAsync();
    }

    // Android back button: ask before leaving so a test is not lost by accident.
    protected override bool OnBackButtonPressed()
    {
        _vm.FinishCommand.Execute(null);
        return true;
    }

    private void OnRequestScrollToNav(int index)
    {
        if (index < 0 || index >= _vm.Nav.Count) return;
        Dispatcher.Dispatch(() =>
        {
            try
            {
                NavList.ScrollTo(index, position: ScrollToPosition.Center, animate: true);
            }
            catch { /* ignore */ }
        });
    }
}
