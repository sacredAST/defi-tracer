using System.Globalization;
using System.Windows.Data;
using CPTrace.Core.Formatting;

namespace CPTrace.App.Converters;

public sealed class CompactNumberConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            double d => CompactNumberFormatter.FormatUsd(d),
            null => string.Empty,
            _ => value.ToString() ?? string.Empty,
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
