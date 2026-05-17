using Quiz.ViewModels;

namespace Quiz.Views;

public partial class ResultPage : ContentPage
{
    public ResultPage(ResultViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
