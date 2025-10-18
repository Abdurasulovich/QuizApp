using Quiz.ViewModels;

namespace Quiz.Views;

public partial class ResultPage : ContentPage
{
	private readonly ResultPageViewModel _viewModel;
	public ResultPage(ResultPageViewModel vm)
	{
		InitializeComponent();
		this.BindingContext = _viewModel = vm;
	}
}