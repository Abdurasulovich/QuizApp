using Quiz.ViewModels.Models;
using System.Globalization;

namespace Quiz.Converters;

public class ButtonHighlightConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length != 2 || values[0] is not Question question || values[1] is not Question selectedQuestion)
            return Colors.Transparent;

        // Agar bu hozirgi tanlangan savol bo'lsa - ko'k
        if (question.Id == selectedQuestion?.Id)
            return Colors.DodgerBlue;

        // Status bo'yicha rang berish
        return question.Status switch
        {
            QuestionStatus.Correct => Colors.Green,
            QuestionStatus.Wrong => Colors.Red,
            _ => Colors.Transparent
        };
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}