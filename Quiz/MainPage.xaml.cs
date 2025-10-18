using Quiz.ViewModels;

namespace Quiz
{
    public partial class MainPage : ContentPage
    {
        private readonly MainPageViewModel _viewModel;
        public MainPage(MainPageViewModel vm)
        {
            try
            {
                InitializeComponent();
                this.BindingContext = _viewModel = vm;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"MainPage Error: {ex.Message}");
            }
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _viewModel.InitializeAsync();
        }
    }
}
