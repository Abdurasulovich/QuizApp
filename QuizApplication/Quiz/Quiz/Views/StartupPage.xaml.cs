using Quiz.ViewModels;

namespace Quiz.Views;

public partial class StartupPage : ContentPage
{
    private readonly StartupViewModel _vm;
    private bool _started;

    public StartupPage(StartupViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
        _vm.Finished += OnFinished;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_started) return;
        _started = true;
        await _vm.RunAsync();
    }

    private void OnFinished()
    {
        Dispatcher.Dispatch(async () => await Shell.Current.GoToAsync("//home"));
    }
}
