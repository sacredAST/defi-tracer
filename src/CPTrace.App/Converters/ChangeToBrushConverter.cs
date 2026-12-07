using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using CPTrace.Core.Formatting;

namespace CPTrace.App.Converters;

/// <summary>
/// Maps a nullable percent-change value to the matching semantic brush
/// (see <c>Themes/SemanticBrushes.xaml</c>): green for positive, red for negative, gray otherwise.
/// ConverterParameter "Soft" returns the low-alpha tint of the same color, for pill backgrounds.
/// </summary>
public sealed class ChangeToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var key = ChangeFormatter.ClassifyDirection(value as double?) switch
        {
            ChangeFormatter.ChangeDirection.Positive => "PositiveChange",
            ChangeFormatter.ChangeDirection.Negative => "NegativeChange",
            _ => "ChangeNeutral",
        };
        key += string.Equals(parameter as string, "Soft", StringComparison.OrdinalIgnoreCase) ? "SoftBrush" : "Brush";

        return Application.Current?.TryFindResource(key) as Brush ?? Brushes.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
