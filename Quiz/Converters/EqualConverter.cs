using System.Globalization;

namespace Quiz.Converters;

public class EqualConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value == null && parameter == null)
            return true;

        if (value == null || parameter == null)
            return false;

        return value.ToString() == parameter.ToString();
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        // RadioButton IsChecked true bo'lganda, parameterni qaytaradi
        if (value is bool isChecked && isChecked)
            return parameter;

        return null;
    }
}