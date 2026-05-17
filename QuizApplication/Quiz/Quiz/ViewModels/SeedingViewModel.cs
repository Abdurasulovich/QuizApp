using CommunityToolkit.Mvvm.ComponentModel;
using Quiz.Services;

namespace Quiz.ViewModels;

public partial class SeedingViewModel : ObservableObject
{
    private readonly ISeedingService _seeding;

    [ObservableProperty] private string stage = "Tayyorlanmoqda...";
    [ObservableProperty] private int current;
    [ObservableProperty] private int total = 1;
    [ObservableProperty] private double progressFraction;
    [ObservableProperty] private bool isFinished;
    [ObservableProperty] private bool isBusy;

    public SeedingViewModel(ISeedingService seeding)
    {
        _seeding = seeding;
    }

    public async Task RunAsync()
    {
        IsBusy = true;
        if (await _seeding.IsSeededAsync())
        {
            IsFinished = true;
            return;
        }

        var progress = new Progress<SeedProgress>(p =>
        {
            Stage = p.Stage;
            Current = p.Current;
            Total = Math.Max(1, p.Total);
            ProgressFraction = (double)p.Current / Total;
            IsBusy = !string.Equals(p.Stage, "Savollarni saqlash");
        });

        await Task.Run(() => _seeding.SeedAsync(progress));
        IsFinished = true;
    }
}
