using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Quiz.Services;

namespace Quiz.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    private readonly IQuizService _quiz;
    private readonly IProgressService _progress;

    [ObservableProperty] private bool isBusy;

    public ObservableCollection<SectionItem> Sections { get; } = new();

    public HomeViewModel(IQuizService quiz, IProgressService progress)
    {
        _quiz = quiz;
        _progress = progress;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            Sections.Clear();
            var list = await _quiz.GetSectionsWithProgressAsync();
            foreach (var s in list)
            {
                int count = s.EndIndex - s.StartIndex + 1;
                Sections.Add(SectionItem.From(s, count));
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task OpenSectionAsync(SectionItem? item)
    {
        if (item is null) return;

        var page = Shell.Current?.CurrentPage;

        if (item.IsCompleted && page is not null)
        {
            await _progress.ResetAsync(item.Id);
        }

        await Shell.Current!.GoToAsync($"quiz?sectionId={item.Id}");
    }
}
