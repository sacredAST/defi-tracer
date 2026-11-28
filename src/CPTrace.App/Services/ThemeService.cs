using System.Windows.Media;
using CPTrace.Core.Models;
using ModernWpf;

namespace CPTrace.App.Services;

public sealed class ThemeService
{
    public void Apply(AppTheme theme, string accentColorHex)
    {
        ThemeManager.Current.ApplicationTheme = theme switch
        {
            AppTheme.Light => ApplicationTheme.Light,
            AppTheme.Dark => ApplicationTheme.Dark,
            _ => null,
        };

        if (TryParseColor(accentColorHex, out var color))
        {
            ThemeManager.Current.AccentColor = color;
        }
    }

    private static bool TryParseColor(string hex, out Color color)
    {
        try
        {
            var converted = ColorConverter.ConvertFromString(hex);
            if (converted is Color parsed)
            {
                color = parsed;
                return true;
            }
        }
        catch (FormatException)
        {
        }

        color = default;
        return false;
    }
}
