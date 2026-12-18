using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Quiz.Services;

namespace Quiz.ViewModels;

public partial class HistoryViewModel : ObservableObject
{
    private readonly IResultService _results;

    [ObservableProperty] private string summaryText = string.Empty;
    [ObservableProperty] private bool hasResults;

    public ObservableCollection<ResultItem> Results { get; } = new();

    public HistoryViewModel(IResultService results)
    {
        _results = results;
    }

    public async Task LoadAsync()
    {
        var all = await _results.GetAllAsync();

        Results.Clear();
        foreach (var r in all) Results.Add(new ResultItem(r));

        HasResults = all.Count > 0;
        SummaryText = HasResults
            ? $"{all.Count} ta test · o'rtacha {all.Average(r => r.Percentage):F0}%"
            : string.Empty;
    }

    [RelayCommand]
    private async Task OpenAsync(ResultItem? item)
    {
        if (item is null) return;
        await Shell.Current.GoToAsync($"result?resultId={item.Id}");
    }

    [RelayCommand]
    private async Task ClearAsync()
    {
        var page = Shell.Current?.CurrentPage;
        if (page is null || !HasResults) return;

        bool ok = await page.DisplayAlertAsync(
            "Natijalarni o'chirish",
            "Barcha natijalar o'chiriladi. Bu amalni qaytarib bo'lmaydi.",
            "O'chirish",
            "Bekor qilish");
        if (!ok) return;

        await _results.DeleteAllAsync();
        await LoadAsync();
    }

    [RelayCommand]
    private async Task BackAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}
