/*using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Quiz.Services;
using Quiz.ViewModels.Models;
using System.Collections.ObjectModel;

namespace Quiz.ViewModels;

[QueryProperty(nameof(SubjectId), "SubjectId")]
[QueryProperty(nameof(SubjectName), "SubjectName")]
public partial class QuestionPageViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;
    public event EventHandler<int> ScrollToQuestionRequested;

    [ObservableProperty]
    private int subjectId;
    [ObservableProperty]
    private bool isAutoAdvancing = false;
    [ObservableProperty]
    private string subjectName;

    [ObservableProperty]
    private ObservableCollection<Question> questions = new();

    [ObservableProperty]
    private Question selectedQuestion;

    [ObservableProperty]
    private int currentQuestionIndex;

    [ObservableProperty]
    private string selectedAnswer;

    [ObservableProperty]
    private bool isLoading = true;

    public int TotalQuestions => Questions.Count;
    public int CurrentQuestionNumber => CurrentQuestionIndex + 1;
    public double Progress => TotalQuestions > 0 ? (double)CurrentQuestionNumber / TotalQuestions : 0;

    public QuestionPageViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    partial void OnSubjectIdChanged(int value)
    {
        if (value > 0)
        {
            _ = LoadQuestionsAsync();
        }
    }

    private async Task LoadQuestionsAsync()
    {
        try
        {
            IsLoading = true;
            System.Diagnostics.Debug.WriteLine($"Loading questions for subject: {SubjectId}");

            var questionEntities = await _databaseService.GetQuestionsBySubjectAsync(SubjectId);

            Questions.Clear();
            int id = 1;
            foreach (var entity in questionEntities)
            {
                Questions.Add(new Question
                {
                    Id = id++,
                    Text = entity.Text,
                    OptionA = entity.OptionA,
                    OptionB = entity.OptionB,
                    OptionC = entity.OptionC,
                    OptionD = entity.OptionD,
                    CorrectAnswer = entity.CorrectAnswer
                });
            }

            System.Diagnostics.Debug.WriteLine($"Loaded {Questions.Count} questions");

            if (Questions.Any())
            {
                SelectQuestion(Questions.First());
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading questions: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void SelectQuestion(Question question)
    {
        if (question == null) return;

        SelectedQuestion = question;
        CurrentQuestionIndex = Questions.IndexOf(question);

        if (!question.IsAnswered)
        {
            SelectedQuestion.OptionABgColor = "Transparent";
            SelectedQuestion.OptionBBgColor = "Transparent";
            SelectedQuestion.OptionCBgColor = "Transparent";
            SelectedQuestion.OptionDBgColor = "Transparent";
        }
        else
        {
            ShowAnswerResults(question);
        }

        SelectedAnswer = question.UserAnswer;

        OnPropertyChanged(nameof(CurrentQuestionNumber));
        OnPropertyChanged(nameof(Progress));
        OnPropertyChanged(nameof(SelectedQuestion));
    }

    private void ShowAnswerResults(Question question)
    {
        var correctColor = "#FF008000";
        var wrongColor = "#FF800080";

        question.OptionABgColor = "Transparent";
        question.OptionBBgColor = "Transparent";
        question.OptionCBgColor = "Transparent";
        question.OptionDBgColor = "Transparent";

        if (question.CorrectAnswer == question.OptionA)
            question.OptionABgColor = correctColor;
        else if (question.CorrectAnswer == question.OptionB)
            question.OptionBBgColor = correctColor;
        else if (question.CorrectAnswer == question.OptionC)
            question.OptionCBgColor = correctColor;
        else if (question.CorrectAnswer == question.OptionD)
            question.OptionDBgColor = correctColor;

        if (!question.IsCorrect)
        {
            if (question.UserAnswer == question.OptionA)
                question.OptionABgColor = wrongColor;
            else if (question.UserAnswer == question.OptionB)
                question.OptionBBgColor = wrongColor;
            else if (question.UserAnswer == question.OptionC)
                question.OptionCBgColor = wrongColor;
            else if (question.UserAnswer == question.OptionD)
                question.OptionDBgColor = wrongColor;
        }
        ScrollToQuestionRequested?.Invoke(this, CurrentQuestionIndex);
    }

    [RelayCommand]
    private void AnswerSelected(string answer)
    {
        try
        {
            if (SelectedQuestion == null || string.IsNullOrEmpty(answer)) return;

            if (SelectedQuestion.IsAnswered) return;

            SelectedQuestion.UserAnswer = answer switch
            {
                "A" => SelectedQuestion.OptionA,
                "B" => SelectedQuestion.OptionB,
                "C" => SelectedQuestion.OptionC,
                "D" => SelectedQuestion.OptionD,
                _ => null
            };

            SelectedAnswer = answer;
            SelectedQuestion.IsAnswered = true;

            SelectedQuestion.Status = SelectedQuestion.IsCorrect
                ? QuestionStatus.Correct
                : QuestionStatus.Wrong;

            ShowAnswerResults(SelectedQuestion);

            OnPropertyChanged(nameof(Questions));
            AutoAdvanceToNextQuestion();

        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error in AnswerSelected: {ex.Message}");
        }
    }

    [RelayCommand]
    private void NavigateToQuestion(Question question)
    {
        if (question == null) return;
        SelectQuestion(question);
    }

    [RelayCommand]
    private async Task NextQuestion()
    {
        if (CurrentQuestionIndex < Questions.Count - 1)
        {
            SelectQuestion(Questions[CurrentQuestionIndex + 1]);
        }
        else
        {
            // Oxirgi savol - Result page ga o'tish
            await NavigateToResultPage();
        }
    }

    [RelayCommand]
    private void PreviousQuestion()
    {
        if (CurrentQuestionIndex > 0)
        {
            SelectQuestion(Questions[CurrentQuestionIndex - 1]);
        }
    }

    private async Task NavigateToResultPage()
    {
        try
        {
            // Barcha savollar javob berilganini tekshirish
            var allAnswered = Questions.All(q => q.IsAnswered);

            if (!allAnswered)
            {
                // Foydalanuvchiga xabar berish
                await Shell.Current.DisplayAlert(
                    "Ogohlantirish",
                    "Iltimos barcha savollarga javob bering!",
                    "OK");
                return;
            }

            // Natijalarni hisoblash
            var correctCount = Questions.Count(q => q.IsCorrect);
            var wrongCount = Questions.Count(q => !q.IsCorrect);
            var percentage = (double)correctCount / Questions.Count * 100;

            // Database ga saqlash
            var result = new QuizResultEntity
            {
                SubjectId = SubjectId,
                TotalQuestions = Questions.Count,
                CorrectAnswers = correctCount,
                WrongAnswers = wrongCount,
                Percentage = percentage,
                CompletedAt = DateTime.Now
            };

            await _databaseService.SaveQuizResultAsync(result);

            // Result page ga o'tish
            var navigationParameter = new Dictionary<string, object>
            {
                { "SubjectName", SubjectName },
                { "TotalQuestions", Questions.Count },
                { "CorrectAnswers", correctCount },
                { "WrongAnswers", wrongCount },
                { "Percentage", percentage }
            };

            await Shell.Current.GoToAsync("ResultPage", navigationParameter);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error navigating to ResultPage: {ex.Message}");
        }
    }

    private async Task AutoAdvanceToNextQuestion()
    {
        IsAutoAdvancing = true;
        await Task.Delay(1000); // 1 sekund kutish

        if (CurrentQuestionIndex < Questions.Count - 1)
            SelectQuestion(Questions[CurrentQuestionIndex + 1]);
        else
            await NavigateToResultPage();

        IsAutoAdvancing = false;
    }
}*/



/*using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Quiz.Services;
using Quiz.ViewModels.Models;
using System.Collections.ObjectModel;

namespace Quiz.ViewModels;

[QueryProperty(nameof(SubjectId), "SubjectId")]
[QueryProperty(nameof(SubjectName), "SubjectName")]
public partial class QuestionPageViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;
    public event EventHandler<int> ScrollToQuestionRequested;

    [ObservableProperty]
    private int subjectId;
    [ObservableProperty]
    private bool isAutoAdvancing = false;
    [ObservableProperty]
    private string subjectName;

    [ObservableProperty]
    private ObservableCollection<Question> questions = new();

    [ObservableProperty]
    private Question selectedQuestion;

    [ObservableProperty]
    private int currentQuestionIndex;

    [ObservableProperty]
    private string selectedAnswer;

    [ObservableProperty]
    private bool isLoading = true;

    public int TotalQuestions => Questions.Count;
    public int CurrentQuestionNumber => CurrentQuestionIndex + 1;
    public double Progress => TotalQuestions > 0 ? (double)CurrentQuestionNumber / TotalQuestions : 0;

    public QuestionPageViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    partial void OnSubjectIdChanged(int value)
    {
        if (value > 0)
        {
            _ = LoadQuestionsAsync();
        }
    }

    private async Task LoadQuestionsAsync()
    {
        try
        {
            IsLoading = true;
            System.Diagnostics.Debug.WriteLine($"Loading questions for subject: {SubjectId}");

            var questionEntities = await _databaseService.GetQuestionsBySubjectAsync(SubjectId);

            // Savollarni shuffle qilish
            var shuffledQuestions = questionEntities.OrderBy(x => Random.Shared.Next()).ToList();

            Questions.Clear();
            int id = 1;
            foreach (var entity in shuffledQuestions)
            {
                // Har bir savol uchun javoblarni shuffle qilish
                var shuffledOptions = ShuffleOptions(
                    entity.OptionA,
                    entity.OptionB,
                    entity.OptionC,
                    entity.OptionD,
                    entity.CorrectAnswer
                );

                Questions.Add(new Question
                {
                    Id = id++,
                    Text = entity.Text,
                    OptionA = shuffledOptions.OptionA,
                    OptionB = shuffledOptions.OptionB,
                    OptionC = shuffledOptions.OptionC,
                    OptionD = shuffledOptions.OptionD,
                    CorrectAnswer = shuffledOptions.CorrectAnswer
                });
            }

            System.Diagnostics.Debug.WriteLine($"Loaded {Questions.Count} questions");

            if (Questions.Any())
            {
                SelectQuestion(Questions.First());
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading questions: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private (string OptionA, string OptionB, string OptionC, string OptionD, string CorrectAnswer)
        ShuffleOptions(string optA, string optB, string optC, string optD, string correctAns)
    {
        // Barcha variantlarni list ga yig'amiz
        var options = new List<string> { optA, optB, optC, optD };

        // Shuffle qilamiz
        var shuffled = options.OrderBy(x => Random.Shared.Next()).ToList();

        return (
            OptionA: shuffled[0],
            OptionB: shuffled[1],
            OptionC: shuffled[2],
            OptionD: shuffled[3],
            CorrectAnswer: correctAns // To'g'ri javob o'zgarmaydi
        );
    }

    private void SelectQuestion(Question question)
    {
        if (question == null) return;

        SelectedQuestion = question;
        CurrentQuestionIndex = Questions.IndexOf(question);

        if (!question.IsAnswered)
        {
            SelectedQuestion.OptionABgColor = "Transparent";
            SelectedQuestion.OptionBBgColor = "Transparent";
            SelectedQuestion.OptionCBgColor = "Transparent";
            SelectedQuestion.OptionDBgColor = "Transparent";
        }
        else
        {
            ShowAnswerResults(question);
        }

        SelectedAnswer = question.UserAnswer;

        OnPropertyChanged(nameof(CurrentQuestionNumber));
        OnPropertyChanged(nameof(Progress));
        OnPropertyChanged(nameof(SelectedQuestion));
    }

    private void ShowAnswerResults(Question question)
    {
        var correctColor = "#FF008000";
        var wrongColor = "#d90429";

        question.OptionABgColor = "Transparent";
        question.OptionBBgColor = "Transparent";
        question.OptionCBgColor = "Transparent";
        question.OptionDBgColor = "Transparent";

        if (question.CorrectAnswer == question.OptionA)
            question.OptionABgColor = correctColor;
        else if (question.CorrectAnswer == question.OptionB)
            question.OptionBBgColor = correctColor;
        else if (question.CorrectAnswer == question.OptionC)
            question.OptionCBgColor = correctColor;
        else if (question.CorrectAnswer == question.OptionD)
            question.OptionDBgColor = correctColor;

        if (!question.IsCorrect)
        {
            if (question.UserAnswer == question.OptionA)
                question.OptionABgColor = wrongColor;
            else if (question.UserAnswer == question.OptionB)
                question.OptionBBgColor = wrongColor;
            else if (question.UserAnswer == question.OptionC)
                question.OptionCBgColor = wrongColor;
            else if (question.UserAnswer == question.OptionD)
                question.OptionDBgColor = wrongColor;
        }
        ScrollToQuestionRequested?.Invoke(this, CurrentQuestionIndex);
    }

    [RelayCommand]
    private void AnswerSelected(string answer)
    {
        try
        {
            if (SelectedQuestion == null || string.IsNullOrEmpty(answer)) return;

            if (SelectedQuestion.IsAnswered) return;

            SelectedQuestion.UserAnswer = answer switch
            {
                "A" => SelectedQuestion.OptionA,
                "B" => SelectedQuestion.OptionB,
                "C" => SelectedQuestion.OptionC,
                "D" => SelectedQuestion.OptionD,
                _ => null
            };

            SelectedAnswer = answer;
            SelectedQuestion.IsAnswered = true;

            SelectedQuestion.Status = SelectedQuestion.IsCorrect
                ? QuestionStatus.Correct
                : QuestionStatus.Wrong;

            ShowAnswerResults(SelectedQuestion);

            OnPropertyChanged(nameof(Questions));
            AutoAdvanceToNextQuestion();

        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error in AnswerSelected: {ex.Message}");
        }
    }

    [RelayCommand]
    private void NavigateToQuestion(Question question)
    {
        if (question == null) return;
        SelectQuestion(question);
    }

    [RelayCommand]
    private async Task NextQuestion()
    {
        if (CurrentQuestionIndex < Questions.Count - 1)
        {
            SelectQuestion(Questions[CurrentQuestionIndex + 1]);
        }
        else
        {
            // Oxirgi savol - Result page ga o'tish
            await NavigateToResultPage();
        }
    }

    [RelayCommand]
    private void PreviousQuestion()
    {
        if (CurrentQuestionIndex > 0)
        {
            SelectQuestion(Questions[CurrentQuestionIndex - 1]);
        }
    }

    private async Task NavigateToResultPage()
    {
        try
        {
            // Barcha savollar javob berilganini tekshirish
            var allAnswered = Questions.All(q => q.IsAnswered);

            if (!allAnswered)
            {
                // Foydalanuvchiga xabar berish
                await Shell.Current.DisplayAlert(
                    "Ogohlantirish",
                    "Iltimos barcha savollarga javob bering!",
                    "OK");
                return;
            }

            // Natijalarni hisoblash
            var correctCount = Questions.Count(q => q.IsCorrect);
            var wrongCount = Questions.Count(q => !q.IsCorrect);
            var percentage = (double)correctCount / Questions.Count * 100;

            // Database ga saqlash
            var result = new QuizResultEntity
            {
                SubjectId = SubjectId,
                TotalQuestions = Questions.Count,
                CorrectAnswers = correctCount,
                WrongAnswers = wrongCount,
                Percentage = percentage,
                CompletedAt = DateTime.Now
            };

            await _databaseService.SaveQuizResultAsync(result);

            // Result page ga o'tish
            var navigationParameter = new Dictionary<string, object>
            {
                { "SubjectName", SubjectName },
                { "TotalQuestions", Questions.Count },
                { "CorrectAnswers", correctCount },
                { "WrongAnswers", wrongCount },
                { "Percentage", percentage }
            };

            await Shell.Current.GoToAsync("ResultPage", navigationParameter);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error navigating to ResultPage: {ex.Message}");
        }
    }

    private async Task AutoAdvanceToNextQuestion()
    {
        IsAutoAdvancing = true;
        await Task.Delay(1000); // 1 sekund kutish

        if (CurrentQuestionIndex < Questions.Count - 1)
            SelectQuestion(Questions[CurrentQuestionIndex + 1]);
        else
            await NavigateToResultPage();

        IsAutoAdvancing = false;
    }
}*/


using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Quiz.Services;
using Quiz.ViewModels.Models;
using System.Collections.ObjectModel;

namespace Quiz.ViewModels;

[QueryProperty(nameof(SubjectId), "SubjectId")]
[QueryProperty(nameof(SubjectName), "SubjectName")]
public partial class QuestionPageViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;
    public event EventHandler<int> ScrollToQuestionRequested;

    [ObservableProperty]
    private int subjectId;
    [ObservableProperty]
    private bool isAutoAdvancing = false;
    [ObservableProperty]
    private string subjectName;

    [ObservableProperty]
    private ObservableCollection<Question> questions = new();

    [ObservableProperty]
    private Question selectedQuestion;

    [ObservableProperty]
    private int currentQuestionIndex;

    [ObservableProperty]
    private string selectedAnswer;

    [ObservableProperty]
    private bool isLoading = true;

    [ObservableProperty]
    private bool isVisible = false;

    public int TotalQuestions => Questions.Count;
    public int CurrentQuestionNumber => CurrentQuestionIndex + 1;
    public double Progress => TotalQuestions > 0 ? (double)CurrentQuestionNumber / TotalQuestions : 0;

    public QuestionPageViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    partial void OnSubjectIdChanged(int value)
    {
        if (value > 0)
        {
            _ = LoadQuestionsAsync();
        }
    }

    private async Task LoadQuestionsAsync()
    {
        try
        {
            IsLoading = true;
            IsVisible = false;
            System.Diagnostics.Debug.WriteLine($"Loading questions for subject: {SubjectId}");

            var questionEntities = await _databaseService.GetQuestionsBySubjectAsync(SubjectId);

            // Savollarni shuffle qilish
            var shuffledQuestions = questionEntities.OrderBy(x => Random.Shared.Next()).ToList();

            Questions.Clear();
            int id = 1;
            foreach (var entity in shuffledQuestions)
            {
                // Har bir savol uchun javoblarni shuffle qilish
                var shuffledOptions = ShuffleOptions(
                    entity.OptionA,
                    entity.OptionB,
                    entity.OptionC,
                    entity.OptionD,
                    entity.CorrectAnswer
                );

                Questions.Add(new Question
                {
                    Id = id++,
                    Text = entity.Text,
                    OptionA = shuffledOptions.OptionA,
                    OptionB = shuffledOptions.OptionB,
                    OptionC = shuffledOptions.OptionC,
                    OptionD = shuffledOptions.OptionD,
                    CorrectAnswer = shuffledOptions.CorrectAnswer
                });
            }

            System.Diagnostics.Debug.WriteLine($"Loaded {Questions.Count} questions");

            if (Questions.Any())
            {
                SelectQuestion(Questions.First());
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading questions: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
            IsVisible = true;
        }
    }

    private (string OptionA, string OptionB, string OptionC, string OptionD, string CorrectAnswer)
        ShuffleOptions(string optA, string optB, string optC, string optD, string correctAns)
    {
        // Barcha variantlarni list ga yig'amiz
        var options = new List<string> { optA, optB, optC, optD };

        // Shuffle qilamiz
        var shuffled = options.OrderBy(x => Random.Shared.Next()).ToList();

        return (
            OptionA: shuffled[0],
            OptionB: shuffled[1],
            OptionC: shuffled[2],
            OptionD: shuffled[3],
            CorrectAnswer: correctAns // To'g'ri javob o'zgarmaydi
        );
    }

    private void SelectQuestion(Question question)
    {
        if (question == null) return;

        SelectedQuestion = question;
        CurrentQuestionIndex = Questions.IndexOf(question);

        if (!question.IsAnswered)
        {
            SelectedQuestion.OptionABgColor = "Transparent";
            SelectedQuestion.OptionBBgColor = "Transparent";
            SelectedQuestion.OptionCBgColor = "Transparent";
            SelectedQuestion.OptionDBgColor = "Transparent";
        }
        else
        {
            ShowAnswerResults(question);
        }

        SelectedAnswer = question.UserAnswer;

        OnPropertyChanged(nameof(CurrentQuestionNumber));
        OnPropertyChanged(nameof(Progress));
        OnPropertyChanged(nameof(SelectedQuestion));

        // Navigation buttonlarni scroll qilish
        ScrollToQuestionRequested?.Invoke(this, CurrentQuestionIndex);
    }

    private void ShowAnswerResults(Question question)
    {
        var correctColor = "#FF008000";
        var wrongColor = "#dd0426";

        question.OptionABgColor = "Transparent";
        question.OptionBBgColor = "Transparent";
        question.OptionCBgColor = "Transparent";
        question.OptionDBgColor = "Transparent";

        if (question.CorrectAnswer == question.OptionA)
            question.OptionABgColor = correctColor;
        else if (question.CorrectAnswer == question.OptionB)
            question.OptionBBgColor = correctColor;
        else if (question.CorrectAnswer == question.OptionC)
            question.OptionCBgColor = correctColor;
        else if (question.CorrectAnswer == question.OptionD)
            question.OptionDBgColor = correctColor;

        if (!question.IsCorrect)
        {
            if (question.UserAnswer == question.OptionA)
                question.OptionABgColor = wrongColor;
            else if (question.UserAnswer == question.OptionB)
                question.OptionBBgColor = wrongColor;
            else if (question.UserAnswer == question.OptionC)
                question.OptionCBgColor = wrongColor;
            else if (question.UserAnswer == question.OptionD)
                question.OptionDBgColor = wrongColor;
        }
        ScrollToQuestionRequested?.Invoke(this, CurrentQuestionIndex);
    }

    [RelayCommand]
    private void AnswerSelected(string answer)
    {
        try
        {
            if (SelectedQuestion == null || string.IsNullOrEmpty(answer)) return;

            if (SelectedQuestion.IsAnswered) return;

            SelectedQuestion.UserAnswer = answer switch
            {
                "A" => SelectedQuestion.OptionA,
                "B" => SelectedQuestion.OptionB,
                "C" => SelectedQuestion.OptionC,
                "D" => SelectedQuestion.OptionD,
                _ => null
            };

            SelectedAnswer = answer;
            SelectedQuestion.IsAnswered = true;

            SelectedQuestion.Status = SelectedQuestion.IsCorrect
                ? QuestionStatus.Correct
                : QuestionStatus.Wrong;

            ShowAnswerResults(SelectedQuestion);

            OnPropertyChanged(nameof(Questions));
            AutoAdvanceToNextQuestion();

        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error in AnswerSelected: {ex.Message}");
        }
    }

    [RelayCommand]
    private void NavigateToQuestion(Question question)
    {
        if (question == null) return;
        SelectQuestion(question);
    }

    [RelayCommand]
    private async Task NextQuestion()
    {
        if (CurrentQuestionIndex < Questions.Count - 1)
        {
            SelectQuestion(Questions[CurrentQuestionIndex + 1]);
        }
        else
        {
            // Oxirgi savol - Result page ga o'tish
            await NavigateToResultPage(false);
        }
    }

    [RelayCommand]
    private void PreviousQuestion()
    {
        if (CurrentQuestionIndex > 0)
        {
            SelectQuestion(Questions[CurrentQuestionIndex - 1]);
        }
    }
    [RelayCommand]
    private async Task FinishQuiz()
    {
        await NavigateToResultPage(true);
    }

    private async Task NavigateToResultPage(bool isUserWanted)
    {
        try
        {
            var allAnswered = Questions.All(q => q.IsAnswered);

            if (isUserWanted)
            {
                bool confirm = await Shell.Current.DisplayAlert(
                    "Tasdiqlash",
                    "Siz haqiqatan ham testni yakunlamoqchimisiz?",
                    "Ha",
                    "Yo'q");

                if (!confirm)
                    return;

                // Javob berilmagan savollarni noto'g'ri deb belgilash
                foreach (var question in Questions.Where(q => !q.IsAnswered))
                {
                    question.IsAnswered = true;
                    question.UserAnswer = null; // Javob berilmagan
                    question.Status = QuestionStatus.Wrong;
                }
            }
            else if (!allAnswered)
            {
                // Foydalanuvchiga xabar berish
                await Shell.Current.DisplayAlert(
                    "Ogohlantirish",
                    "Iltimos barcha savollarga javob bering!",
                    "OK");
                return;
            }

            // Natijalarni hisoblash
            var correctCount = Questions.Count(q => q.IsCorrect);
            var wrongCount = Questions.Count(q => !q.IsCorrect);
            var percentage = (double)correctCount / Questions.Count * 100;

            // Database ga saqlash
            var result = new QuizResultEntity
            {
                SubjectId = SubjectId,
                TotalQuestions = Questions.Count,
                CorrectAnswers = correctCount,
                WrongAnswers = wrongCount,
                Percentage = percentage,
                CompletedAt = DateTime.Now
            };

            await _databaseService.SaveQuizResultAsync(result);

            // Result page ga o'tish
            var navigationParameter = new Dictionary<string, object>
            {
                { "SubjectId", SubjectId },
                { "SubjectName", SubjectName },
                { "TotalQuestions", Questions.Count },
                { "CorrectAnswers", correctCount },
                { "WrongAnswers", wrongCount },
                { "Percentage", percentage }
            };

            await Shell.Current.GoToAsync("ResultPage", navigationParameter);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error navigating to ResultPage: {ex.Message}");
        }
    }

    private async Task AutoAdvanceToNextQuestion()
    {
        IsAutoAdvancing = true;
        await Task.Delay(500);

        if (CurrentQuestionIndex < Questions.Count - 1)
            SelectQuestion(Questions[CurrentQuestionIndex + 1]);
        else
            await NavigateToResultPage(false);

        IsAutoAdvancing = false;
    }
}