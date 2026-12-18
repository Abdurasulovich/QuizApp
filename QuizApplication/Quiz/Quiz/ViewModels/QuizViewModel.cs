using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Quiz.Models;
using Quiz.Services;
using System.Collections.ObjectModel;

namespace Quiz.ViewModels;

[QueryProperty(nameof(SubjectId), "subjectId")]
[QueryProperty(nameof(Count), "count")]
[QueryProperty(nameof(ShuffleFlag), "shuffle")]
public partial class QuizViewModel : ObservableObject
{
    private readonly IQuizService _quiz;
    private readonly IResultService _results;

    private List<Question> _questions = new();
    private readonly Dictionary<int, int> _answers = new();          // questionId → optionId
    private readonly Dictionary<int, List<int>> _shuffleCache = new(); // questionId → option order
    private DateTime _startedAt;
    private bool _initialized;
    private bool _finished;

    [ObservableProperty] private int subjectId;
    [ObservableProperty] private int count;
    [ObservableProperty] private int shuffleFlag = 1;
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

    public QuizViewModel(IQuizService quiz, IResultService results)
    {
        _quiz = quiz;
        _results = results;
    }

    public async Task InitializeAsync()
    {
        if (_initialized || IsBusy) return;
        IsBusy = true;
        try
        {
            var subject = await _quiz.GetSubjectAsync(SubjectId);
            Title = subject?.Title ?? "Test";

            _questions = await _quiz.GetQuestionsForTestAsync(
                SubjectId, Count > 0 ? Count : null, ShuffleFlag != 0);
            _answers.Clear();
            _shuffleCache.Clear();
            _startedAt = DateTime.Now;
            _initialized = true;

            TotalQuestions = _questions.Count;
            BuildNav();
            LoadQuestion(0);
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
            Nav.Add(new NavItem { Index = i });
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
            shuffled = cachedOrder.Where(byId.ContainsKey).Select(id => byId[id]).ToList();
        }
        else
        {
            shuffled = q.Options.OrderBy(_ => Random.Shared.Next()).ToList();
            _shuffleCache[q.Id] = shuffled.Select(o => o.Id).ToList();
        }

        foreach (var old in Options) old.Dispose();
        Options.Clear();

        bool answered = _answers.TryGetValue(q.Id, out int selectedOptId);

        foreach (var o in shuffled)
        {
            var item = new OptionItem { Id = o.Id, Text = o.Text, IsCorrect = o.IsCorrect };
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
    private async Task SelectAsync(OptionItem? opt)
    {
        if (opt is null || IsAnswered || _finished) return;

        IsAnswered = true;
        opt.IsSelected = true;
        if (opt.IsCorrect)
        {
            opt.RevealCorrect = true;
        }
        else
        {
            opt.RevealWrong = true;
            foreach (var o in Options.Where(o => o.IsCorrect)) o.RevealCorrect = true;
        }

        var q = _questions[CurrentIndex];
        _answers[q.Id] = opt.Id;

        var nav = Nav[CurrentIndex];
        nav.IsAnswered = true;
        nav.IsCorrect = opt.IsCorrect;

        await Task.Delay(1000);

        if (_answers.Count >= TotalQuestions)
        {
            await CompleteAsync();
            return;
        }

        // Go to the next unanswered question (wraps around to skipped ones).
        int next = NextUnansweredIndex(CurrentIndex);
        if (next >= 0) LoadQuestion(next);
    }

    private int NextUnansweredIndex(int from)
    {
        for (int step = 1; step <= TotalQuestions; step++)
        {
            int i = (from + step) % TotalQuestions;
            if (!_answers.ContainsKey(_questions[i].Id)) return i;
        }
        return -1;
    }

    [RelayCommand]
    private async Task FinishAsync()
    {
        if (_finished) return;
        var page = Shell.Current?.CurrentPage;
        if (page is null) return;

        if (_answers.Count == 0)
        {
            bool leave = await page.DisplayAlertAsync(
                "Chiqish",
                "Hali birorta savolga javob bermadingiz. Testdan chiqasizmi? Natija saqlanmaydi.",
                "Ha, chiqish",
                "Davom etish");
            if (leave) await Shell.Current!.GoToAsync("..");
            return;
        }

        int unanswered = TotalQuestions - _answers.Count;
        string message = unanswered > 0
            ? $"{unanswered} ta savolga javob berilmagan. Testni yakunlaysizmi? Javobsiz savollar noto'g'ri hisoblanadi."
            : "Testni yakunlaysizmi?";

        bool confirm = await page.DisplayAlertAsync("Yakunlash", message, "Ha, yakunlash", "Davom etish");
        if (!confirm) return;

        await CompleteAsync();
    }

    private async Task CompleteAsync()
    {
        if (_finished) return;
        _finished = true;

        int correct = 0;
        foreach (var q in _questions)
        {
            if (_answers.TryGetValue(q.Id, out var optId) && q.Options.Any(o => o.Id == optId && o.IsCorrect))
                correct++;
        }
        int answered = _answers.Count;

        var result = await _results.SaveAsync(new TestResult
        {
            SubjectId = SubjectId,
            SubjectTitle = Title,
            TotalQuestions = TotalQuestions,
            CorrectCount = correct,
            WrongCount = answered - correct,
            UnansweredCount = TotalQuestions - answered,
            Percentage = TotalQuestions == 0 ? 0 : (double)correct / TotalQuestions * 100,
            Shuffled = ShuffleFlag != 0,
            StartedAt = _startedAt,
            FinishedAt = DateTime.Now
        });

        // Replace the quiz (and setup) pages with the result page; Back then goes home.
        await Shell.Current.GoToAsync($"//home/result?resultId={result.Id}");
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
}
