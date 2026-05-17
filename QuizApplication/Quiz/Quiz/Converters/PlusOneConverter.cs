using System.Globalization;

namespace Quiz.Converters;

public class PlusOneConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int i ? i + 1 : value!;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int i ? i - 1 : value!;
}
