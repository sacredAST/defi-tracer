using System.Globalization;
using System.Windows.Data;
using CPTrace.Core.Formatting;

namespace CPTrace.App.Converters;

/// <summary>
/// Formats a nullable percent-change value as "▲ +1.52%" / "▼ -3.04%" / "—" for null.
/// </summary>
public sealed class ChangePercentConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return ChangeFormatter.FormatPercent(value as double?);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
