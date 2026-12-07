using System.Globalization;
using System.Windows.Data;

namespace CPTrace.App.Converters;

/// <summary>Turns a 0-based ItemsControl.AlternationIndex into a 1-based rank ("1", "2", ...).</summary>
public sealed class IndexToRankConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is int index ? (index + 1).ToString(CultureInfo.InvariantCulture) : string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
