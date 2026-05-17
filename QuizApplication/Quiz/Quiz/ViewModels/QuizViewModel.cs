using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Quiz.Models;
using Quiz.Services;
using System.Collections.ObjectModel;
using System.Text.Json;

namespace Quiz.ViewModels;

[QueryProperty(nameof(SectionId), "sectionId")]
public partial class QuizViewModel : ObservableObject
{
    private readonly IQuizService _quiz;
    private readonly IProgressService _progressSvc;

    private List<Question> _questions = new();
    private UserProgress _progress = null!;
    private Dictionary<int, int> _answers = new();
    private readonly Dictionary<int, List<int>> _shuffleCache = new();
    private readonly Random _rng = new();

    [ObservableProperty] private int sectionId;
    [ObservableProperty] private string title = string.Empty;
    [ObservableProperty] private string questionText = string.Empty;
    [ObservableProperty] private int currentIndex;
    [ObservableProperty] private int totalQuestions;
    [ObservableProperty] private bool isAnswered;
    [ObservableProperty] private bool canGoPrev;
    [ObservableProperty] private bool canGoNext;
    [ObservableProperty] private bool isBusy;

    public ObservableCollection<OptionItem> Options { get; } = new();
    public ObservableCollection<NavItem> Nav { get; } = new();

    public event Action<int>? RequestScrollToNav;

    public QuizViewModel(IQuizService quiz, IProgressService progressSvc)
    {
        _quiz = quiz;
        _progressSvc = progressSvc;
    }

    public async Task InitializeAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            _shuffleCache.Clear();
            _questions = await _quiz.GetQuestionsForSectionAsync(SectionId);
            _progress = await _progressSvc.GetOrCreateAsync(SectionId);
            _answers = DeserializeAnswers(_progress.AnswersJson);

            TotalQuestions = _questions.Count;
            Title = TotalQuestions > 0
                ? $"Bo'lim {_questions[0].Section?.Title ?? string.Empty}".TrimEnd()
                : "Bo'lim";

            BuildNav();
            LoadQuestion(Math.Clamp(_progress.LastQuestionIndex, 0, Math.Max(0, TotalQuestions - 1)));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void BuildNav()
    {
        Nav.Clear();
        for (int i = 0; i < TotalQuestions; i++)
        {
            var item = new NavItem { Index = i };
            if (_answers.TryGetValue(_questions[i].Id, out var selectedOptId))
            {
                item.IsAnswered = true;
                item.IsCorrect = _questions[i].Options.Any(o => o.Id == selectedOptId && o.IsCorrect);
            }
            Nav.Add(item);
        }
    }

    private void LoadQuestion(int index)
    {
        if (index < 0 || index >= _questions.Count) return;

        CurrentIndex = index;
        var q = _questions[index];
        QuestionText = q.Text;

        List<AnswerOption> shuffled;
        if (_shuffleCache.TryGetValue(q.Id, out var cachedOrder))
        {
            var byId = q.Options.ToDictionary(o => o.Id);
            shuffled = cachedOrder
                .Where(byId.ContainsKey)
                .Select(id => byId[id])
                .ToList();
        }
        else
        {
            shuffled = q.Options.OrderBy(_ => _rng.Next()).ToList();
            _shuffleCache[q.Id] = shuffled.Select(o => o.Id).ToList();
        }

        Options.Clear();

        _answers.TryGetValue(q.Id, out int selectedOptId);
        bool answered = selectedOptId != 0;

        foreach (var o in shuffled)
        {
            var item = new OptionItem
            {
                Id = o.Id,
                Text = o.Text,
                IsCorrect = o.IsCorrect
            };
            if (answered)
            {
                if (o.Id == selectedOptId)
                {
                    item.IsSelected = true;
                    if (o.IsCorrect) item.RevealCorrect = true;
                    else item.RevealWrong = true;
                }
                else if (o.IsCorrect)
                {
                    item.RevealCorrect = true;
                }
            }
            Options.Add(item);
        }

        IsAnswered = answered;

        foreach (var n in Nav) n.IsCurrent = n.Index == index;
        CanGoPrev = index > 0;
        CanGoNext = index < TotalQuestions - 1;

        RequestScrollToNav?.Invoke(index);
    }

    [RelayCommand]
    private async Task FinishAsync()
    {
        var page = Shell.Current?.CurrentPage;
        if (page is null) return;

        bool confirm = await page.DisplayAlertAsync(
            "Yakunlash",
            "Quizni hozir yakunlashni xohlaysizmi? Joriy natijangiz ko'rsatiladi.",
            "Ha, yakunlash",
            "Davom etish");

        if (!confirm) return;

        if (_progress is not null)
        {
            _progress.AnswersJson = JsonSerializer.Serialize(_answers);
            await _progressSvc.SaveAsync(_progress);
        }

        int correct = _progress?.CorrectCount ?? 0;
        int wrong = _progress?.WrongCount ?? 0;
        int total = TotalQuestions == 0 ? 1 : TotalQuestions;
        double percentage = (double)correct / _questions.Count() * 100;

        await Shell.Current!.GoToAsync(
            $"result?sectionId={SectionId}&correct={correct}&wrong={wrong}&percentage={percentage}&total={total}");
    }

    [RelayCommand]
    private async Task SelectAsync(OptionItem? opt)
    {
        if (opt is null || IsAnswered) return;

        IsAnswered = true;
        opt.IsSelected = true;
        if (opt.IsCorrect)
        {
            opt.RevealCorrect = true;
            _progress.CorrectCount++;
        }
        else
        {
            opt.RevealWrong = true;
            _progress.WrongCount++;
            foreach (var o in Options.Where(o => o.IsCorrect)) o.RevealCorrect = true;
        }

        var q = _questions[CurrentIndex];
        _answers[q.Id] = opt.Id;

        var nav = Nav[CurrentIndex];
        nav.IsAnswered = true;
        nav.IsCorrect = opt.IsCorrect;

        if (CurrentIndex >= _progress.LastQuestionIndex)
            _progress.LastQuestionIndex = CurrentIndex;

        _progress.AnswersJson = JsonSerializer.Serialize(_answers);
        _progress.IsCompleted = _answers.Count >= TotalQuestions;
        await _progressSvc.SaveAsync(_progress);

        await Task.Delay(1000);

        if (_progress.IsCompleted)
        {
            var percentage = (double)_progress.CorrectCount / TotalQuestions * 100;
            await Shell.Current.GoToAsync(
                $"result?sectionId={SectionId}&correct={_progress.CorrectCount}&wrong={_progress.WrongCount}&percentage={percentage}");
            return;
        }

        if (CurrentIndex < TotalQuestions - 1)
            LoadQuestion(CurrentIndex + 1);
    }

    [RelayCommand]
    private void Next()
    {
        if (CurrentIndex < TotalQuestions - 1) LoadQuestion(CurrentIndex + 1);
    }

    [RelayCommand]
    private void Prev()
    {
        if (CurrentIndex > 0) LoadQuestion(CurrentIndex - 1);
    }

    [RelayCommand]
    private void GoTo(NavItem? item)
    {
        if (item is null) return;
        LoadQuestion(item.Index);
    }

    public async Task PersistAsync()
    {
        if (_progress is null) return;
        _progress.AnswersJson = JsonSerializer.Serialize(_answers);
        await _progressSvc.SaveAsync(_progress);
    }

    private static Dictionary<int, int> DeserializeAnswers(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json == "{}") return new();
        try
        {
            return JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? new();
        }
        catch
        {
            return new();
        }
    }
}
