using System.Windows;
using System.Windows.Media;
using CPTrace.Core.Models;
using ModernWpf;

namespace CPTrace.App.Services;

/// <summary>
/// Applies light/dark, accent and style pack, then writes the app's own surface palette
/// (canvas, sidebar, cards, dividers, muted text) as direct Application resources. Direct keys
/// win over merged dictionaries, so these override the neutral defaults in the CardStyle packs
/// while the packs keep owning shape (radius, shadow, padding).
/// </summary>
public sealed class ThemeService
{
    private static readonly IReadOnlyDictionary<AppStyle, string> StylePackPaths = new Dictionary<AppStyle, string>
    {
        [AppStyle.Soft] = "Styles/CardStyle.Soft.xaml",
        [AppStyle.Flat] = "Styles/CardStyle.Flat.xaml",
        [AppStyle.Glass] = "Styles/CardStyle.Glass.xaml",
    };

    /// <summary>Raised after every Apply so chrome that caches colors (charts, tray) can refresh.</summary>
    public event EventHandler? ThemeApplied;

    public bool IsDark => ThemeManager.Current.ActualApplicationTheme == ApplicationTheme.Dark;

    public void Apply(AppTheme theme, string accentColorHex, AppStyle style)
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

        ApplyStyle(style);
        ApplyPalette(style);
        ThemeApplied?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyPalette(AppStyle style)
    {
        var resources = Application.Current?.Resources;
        if (resources is null)
        {
            return;
        }

        var dark = IsDark;
        var glass = style == AppStyle.Glass;

        // "Midnight" dark: blue-tinted slate rather than neutral gray, so the accent glow and
        // status colors sit on a cohesive background. Light: cool off-white canvas, white cards.
        Set(resources, "AppCanvasBackgroundBrush", dark ? "#0B0E14" : "#F3F5F9");
        Set(resources, "AppSidebarBackgroundBrush", dark ? "#0E121A" : "#FFFFFF");
        Set(resources, "AppDividerBrush", dark ? "#1B2130" : "#E3E7EE");
        Set(resources, "AppTextMutedBrush", dark ? "#8B94A7" : "#5D6879");
        Set(resources, "AppTextSubtleBrush", dark ? "#5F687A" : "#8A94A5");
        Set(resources, "CaptionButtonHoverBrush", dark ? "#1F2533" : "#E8EBF1");

        if (glass)
        {
            Set(resources, "CardBackgroundBrush", dark ? "#0FFFFFFF" : "#B8FFFFFF");
            Set(resources, "CardBorderBrush", dark ? "#1FFFFFFF" : "#D9FFFFFF");
            Set(resources, "CardHoverBackgroundBrush", dark ? "#1AFFFFFF" : "#14000000");
            Set(resources, "CardInsetBackgroundBrush", dark ? "#0AFFFFFF" : "#80FFFFFF");
        }
        else
        {
            Set(resources, "CardBackgroundBrush", dark ? "#121722" : "#FFFFFF");
            Set(resources, "CardBorderBrush", dark ? "#1E2533" : "#E2E6ED");
            Set(resources, "CardHoverBackgroundBrush", dark ? "#192030" : "#F0F3F8");
            Set(resources, "CardInsetBackgroundBrush", dark ? "#0E131C" : "#F6F8FB");
        }
    }

    private static void Set(ResourceDictionary resources, string key, string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        resources[key] = brush;
    }

    private static void ApplyStyle(AppStyle style)
    {
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        var newDictionary = new ResourceDictionary
        {
            Source = new Uri($"/CPTrace.App;component/{StylePackPaths[style]}", UriKind.Relative),
        };

        var merged = app.Resources.MergedDictionaries;
        for (var i = 0; i < merged.Count; i++)
        {
            if (merged[i].Source?.OriginalString.Contains("CardStyle", StringComparison.OrdinalIgnoreCase) == true)
            {
                merged[i] = newDictionary;
                return;
            }
        }

        merged.Add(newDictionary);
    }

    private static bool TryParseColor(string hex, out Color color)
    {
        try
        {
            if (ColorConverter.ConvertFromString(hex) is Color parsed)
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
