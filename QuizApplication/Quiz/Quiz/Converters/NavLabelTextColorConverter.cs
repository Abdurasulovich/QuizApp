using System.Globalization;

namespace Quiz.Converters;

public class NavLabelTextColorConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        // values[0] = IsAnswered (bool)
        // values[1] = IsCurrent (bool)
        if (values[0] is bool isAnswered && values[1] is bool isCurrent)
        {
            if (isAnswered || isCurrent)
                return Colors.White;
        }

        // Default: theme ga qarab
        return Application.Current?.RequestedTheme == AppTheme.Dark
            ? Colors.White
            : Color.FromArgb("#1C1C1E");
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}