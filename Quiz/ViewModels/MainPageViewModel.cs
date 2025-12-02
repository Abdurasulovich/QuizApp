using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Quiz.Services;
using Quiz.ViewModels.Models;
using Quiz.Views;
using System.Collections.ObjectModel;

namespace Quiz.ViewModels;

public partial class MainPageViewModel : ObservableObject
{
    /*[ObservableProperty]
    private ObservableCollection<Subject> subjects;
    [ObservableProperty]
    private string selectedSubject = "";
    public MainPageViewModel()
    {
        Subjects = new ObservableCollection<Subject>
        {
           new Subject { Id=0, Name = "Math", ImageUrl = "math" },
           new Subject { Id=1, Name = "History", ImageUrl = "history" },
           new Subject { Id=2, Name = "Science", ImageUrl = "science" },
           new Subject { Id=3, Name = "Geography", ImageUrl = "geography" },
           new Subject { Id=4, Name = "Literature", ImageUrl = "literature" },
           new Subject { Id=5, Name = "Art", ImageUrl = "art" },
        };

    }

    public async Task GoToDetails(Subject subject)
    {
        if (subject == null)
            return;
        // Navigate to the details page, passing the selected subject as a parameter
        var vm = new QuestionPageViewModel();
        var page = new QuestionPage(vm);
        await Shell.Current.Navigation.PushAsync(page, false);
    }
    */

    private readonly DatabaseService _databaseService;
    private readonly IServiceProvider _serviceProvider;

    [ObservableProperty]
    private ObservableCollection<SubjectEntity> subjects = new();

    [ObservableProperty]
    private bool isLoading = true;
    [ObservableProperty]
    private bool isVisible = true;
    [ObservableProperty]
    private string subjectName = string.Empty;
    [ObservableProperty]
    private string loadingMessage = "Savollar yuklanmoqda...";

    public MainPageViewModel(DatabaseService databaseService, IServiceProvider serviceProvider)
    {
        _databaseService = databaseService;
        _serviceProvider = serviceProvider;
    }

    public async Task InitializeAsync()
    {
        try
        {
            IsLoading = true;
            IsVisible = true;
            LoadingMessage = "Fanlar ro'yxati yuklanmoqda...";

            var subjectsList = await _databaseService.GetAllSubjectsAsync();
            MainThread.BeginInvokeOnMainThread(() =>
            {
                Subjects.Clear();
                foreach (var subject in subjectsList)
                {
                    subject.Image = $"mintaqaviy_iqtisodiyot";
                    Subjects.Add(subject);
                }
            });

            System.Diagnostics.Debug.WriteLine($"Loaded {Subjects.Count} subjects");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading subjects: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task SelectSubject(SubjectEntity subject)
    {
        if (subject == null)
            return;

        try
        {
            IsLoading = true;
            IsVisible = false;
            SubjectName = subject.Name;
            System.Diagnostics.Debug.WriteLine($"Selected subject: {subject.Name}");

            // QuestionPage ga o'tish va SubjectId ni uzatish
            var navigationParameter = new Dictionary<string, object>
        {
            { "SubjectId", subject.Id },
            { "SubjectName", subject.Name }
        };

            // Navigatsiya oldidan bir oz kutish
            await Task.Delay(300); // 300ms

            await Shell.Current.GoToAsync("QuestionPage", navigationParameter);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error navigating to QuestionPage: {ex.Message}");
            // Xatolik bo'lsa, UI ni qayta tiklash
            IsLoading = false;
            IsVisible = true;
        }
        finally 
        {             
            IsLoading = false;
            IsVisible = true;
        }
    }

}
