using System.Globalization;
using System.Windows.Data;

namespace CPTrace.App.Converters;

public sealed class ChainsJoinConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is IEnumerable<string> chains ? string.Join(", ", chains) : string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
