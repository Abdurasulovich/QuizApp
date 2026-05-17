using Quiz.ViewModels;

namespace Quiz.Views;

public partial class SeedingPage : ContentPage
{
    private readonly SeedingViewModel _vm;

    public SeedingPage(SeedingViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
        _vm.PropertyChanged += OnVmChanged;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.RunAsync();
    }

    private async void OnVmChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SeedingViewModel.IsFinished) && _vm.IsFinished)
        {
            await Shell.Current.GoToAsync("//home");
        }
    }
}
