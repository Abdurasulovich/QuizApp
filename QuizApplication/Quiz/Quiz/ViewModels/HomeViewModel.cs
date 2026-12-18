using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Quiz.Services;

namespace Quiz.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    private readonly IQuizService _quiz;
    private readonly IResultService _results;
    private readonly ISubjectSyncService _sync;

    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isRefreshing;
    [ObservableProperty] private string? statusMessage;

    public bool HasStatus => !string.IsNullOrEmpty(StatusMessage);

    public ObservableCollection<SubjectItem> Subjects { get; } = new();

    public HomeViewModel(IQuizService quiz, IResultService results, ISubjectSyncService sync)
    {
        _quiz = quiz;
        _results = results;
        _sync = sync;
    }

    partial void OnStatusMessageChanged(string? value) => OnPropertyChanged(nameof(HasStatus));

    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var subjects = await _quiz.GetSubjectsAsync();
            var latest = await _results.GetLatestBySubjectAsync();

            Subjects.Clear();
            foreach (var s in subjects)
                Subjects.Add(SubjectItem.From(s, latest.GetValueOrDefault(s.Id)));

            StatusMessage = DescribeSync(_sync.LastResult);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Pull-to-refresh: download new or changed tests from Google Drive.</summary>
    [RelayCommand]
    private async Task RefreshAsync()
    {
        try
        {
            await Task.Run(() => _sync.SyncAsync());
            await LoadAsync();
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    [RelayCommand]
    private async Task OpenSubjectAsync(SubjectItem? item)
    {
        if (item is null) return;
        await Shell.Current.GoToAsync($"setup?subjectId={item.Id}");
    }

    [RelayCommand]
    private async Task OpenHistoryAsync()
    {
        await Shell.Current.GoToAsync("history");
    }

    private static string? DescribeSync(SyncResult? r)
    {
        if (r is null) return null;
        if (!r.Success)
            return $"Internet yo'q yoki Drive xatosi — saqlangan testlar ko'rsatilmoqda.\n{r.Error}";
        if (r.Warnings.Count > 0)
            return string.Join("\n", r.Warnings);
        return null;
    }
}
