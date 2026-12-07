using System.Globalization;
using System.Windows.Data;

namespace CPTrace.App.Converters;

/// <summary>
/// Two-way bridge between an enum property and a group of RadioButtons: IsChecked is true when
/// the value's name equals ConverterParameter, and checking a button writes that enum value back.
/// </summary>
public sealed class EnumEqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is not null && string.Equals(value.ToString(), parameter as string, StringComparison.Ordinal);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is true && parameter is string name ? Enum.Parse(targetType, name) : Binding.DoNothing;
    }
}
