using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using CPTrace.Core.Models;

namespace CPTrace.App.Converters;

/// <summary>
/// Maps a <see cref="HealthStatus"/> to its semantic brush (HealthOnlineBrush, HealthDownBrush, ...).
/// ConverterParameter "Soft" returns the low-alpha tint instead, for status-pill backgrounds.
/// </summary>
public sealed class HealthToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var status = value is HealthStatus s ? s : HealthStatus.Unknown;
        var soft = string.Equals(parameter as string, "Soft", StringComparison.OrdinalIgnoreCase);
        var key = $"Health{status}{(soft ? "SoftBrush" : "Brush")}";
        return Application.Current?.TryFindResource(key) as Brush ?? Brushes.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
