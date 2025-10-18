using System.Globalization;

namespace Quiz.Converters;


// Border rangini belgilaydi (tanlangan javob uchun)
public class AnswerBorderColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var selectedAnswer = value?.ToString();
        var currentOption = parameter?.ToString();

        // Agar bu javob tanlangan bo'lsa - ko'k rang
        if (!string.IsNullOrEmpty(selectedAnswer) && selectedAnswer == currentOption)
        {
            return Colors.DodgerBlue;
        }

        // Tanlangan javob bo'lmasa - shaffof
        return Colors.Transparent;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
