using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Quiz.Services;

namespace Quiz.ViewModels;

public partial class StartupViewModel : ObservableObject
{
    private readonly ISubjectSyncService _sync;
    private readonly IQuizService _quiz;

    [ObservableProperty] private string stage = "Tayyorlanmoqda...";
    [ObservableProperty] private double progressFraction;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string? errorMessage;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    /// <summary>Raised when the home page can be shown.</summary>
    public event Action? Finished;

    public StartupViewModel(ISubjectSyncService sync, IQuizService quiz)
    {
        _sync = sync;
        _quiz = quiz;
    }

    partial void OnErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasError));

    [RelayCommand]
    public async Task RunAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = null;
        ProgressFraction = 0;
        try
        {
            var progress = new Progress<SyncProgress>(p =>
            {
                Stage = p.Total > 1 ? $"{p.Stage} ({p.Current + 1}/{p.Total})" : p.Stage;
                ProgressFraction = p.Total == 0 ? 0 : (double)p.Current / p.Total;
            });

            var result = await Task.Run(() => _sync.SyncAsync(progress));
            bool hasSubjects = (await _quiz.GetSubjectsAsync()).Count > 0;

            // Offline but tests were downloaded before: go on with the saved copy.
            if (result.Success || hasSubjects)
            {
                Finished?.Invoke();
                return;
            }

            ErrorMessage = result.Error ?? "Testlarni yuklab bo'lmadi.";
            Stage = "Testlar yuklanmadi";
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            Stage = "Xatolik";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
