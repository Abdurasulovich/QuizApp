using System.Globalization;

namespace Quiz.Converters;

public class AnswerBackgroundColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        // value — bu SelectedAnswer (tanlangan javob)
        // parameter — bu currentOption (A, B, C yoki D)
        // qo‘shimcha: to‘g‘ri javob ViewModel ichida bo‘ladi (masalan: SelectedQuestion.CorrectAnswer)
        var selectedAnswer = value?.ToString();
        var currentOption = parameter?.ToString();

        // Agar hech narsa tanlanmagan bo‘lsa — oq rang
        if (string.IsNullOrEmpty(selectedAnswer))
            return Colors.White;

        // Agar variant to‘g‘ri bo‘lsa — yashil
        var correctAnswer = (App.Current?.MainPage?.BindingContext as Quiz.ViewModels.QuestionPageViewModel)?
            .SelectedQuestion?.CorrectAnswer;

        if (currentOption == correctAnswer)
            return Colors.LightGreen;

        // Agar variant tanlangan, ammo noto‘g‘ri bo‘lsa — qizil
        if (currentOption == selectedAnswer)
            return Colors.LightCoral;

        // Aks holda — oq
        return Colors.White;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
