using System.Globalization;

namespace Quiz.Converters;

public class GreaterThanConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value == null || parameter == null)
            return false;

        // value va parameterni int ga o'tkazish
        if (int.TryParse(value.ToString(), out int intValue) &&
            int.TryParse(parameter.ToString(), out int intParameter))
        {
            return intValue > intParameter;
        }

        return false;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}