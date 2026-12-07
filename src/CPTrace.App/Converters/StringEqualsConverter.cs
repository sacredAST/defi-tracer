using System.Globalization;
using System.Windows.Data;

namespace CPTrace.App.Converters;

/// <summary>
/// Compares two bound strings (case-insensitive); returns "Selected" when equal, else null.
/// Used to drive the selection-ring trigger on <c>SwatchButtonStyle</c> (see Styles/CardStyle.xaml).
/// </summary>
public sealed class StringEqualsConverter : IMultiValueConverter
{
    public object? Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Length == 2 && values[0] is string a && values[1] is string b &&
            string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
        {
            return "Selected";
        }

        return null;
    }

    public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
