using Quiz.ViewModels;
using Quiz.ViewModels.Models;

namespace Quiz.Views;

public partial class QuestionPage : ContentPage
{
	private readonly QuestionPageViewModel _viewModel;
    public QuestionPage(QuestionPageViewModel vm)
	{
        try
        {
            System.Diagnostics.Debug.WriteLine("QuestionPage: Starting initialization");
            InitializeComponent();
            System.Diagnostics.Debug.WriteLine("QuestionPage: InitializeComponent done");
		    this.BindingContext = _viewModel = vm;

            System.Diagnostics.Debug.WriteLine("QuestionPage: ViewModel bound");
            _viewModel.ScrollToQuestionRequested += OnScrollToQuestionRequested;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"QuestionPage Error: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
        }
    }

    private void OnScrollToQuestionRequested(object sender, int questionIndex)
    {
        var collectionView = this.FindByName<CollectionView>("QuestionsCollectionView");

        if (collectionView != null && _viewModel.Questions.Count > questionIndex)
        {
            var question = _viewModel.Questions[questionIndex];
            collectionView.ScrollTo(question, position: ScrollToPosition.Center, animate: true);
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        // Event dan unsubscribe qilamiz (memory leak oldini olish uchun)
        if (_viewModel != null)
        {
            _viewModel.ScrollToQuestionRequested -= OnScrollToQuestionRequested;
        }
    }

    private void collectionView_Scrolled(object sender, ItemsViewScrolledEventArgs e)
    {

    }
}