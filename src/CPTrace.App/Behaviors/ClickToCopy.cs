using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace CPTrace.App.Behaviors;

/// <summary>
/// Makes a displayed value copyable: hover highlights it with a hand cursor and a
/// "Click to copy" tooltip; a click puts <see cref="TextProperty"/> (the full-precision value,
/// e.g. "$12,345,678,901" behind a "$12.35B" label) on the clipboard and raises
/// <see cref="Copied"/>, which MainWindow turns into a toast.
/// Usage: <c>&lt;TextBlock Text="{Binding Tvl, Converter=...}" behaviors:ClickToCopy.Text="{Binding Tvl, StringFormat=...}" /&gt;</c>
/// </summary>
public static class ClickToCopy
{
    public static event EventHandler<string>? Copied;

    public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
        "Text", typeof(string), typeof(ClickToCopy), new PropertyMetadata(null, OnTextChanged));

    public static string? GetText(DependencyObject d) => (string?)d.GetValue(TextProperty);

    public static void SetText(DependencyObject d, string? value) => d.SetValue(TextProperty, value);

    private static readonly DependencyProperty IsAttachedProperty = DependencyProperty.RegisterAttached(
        "IsAttached", typeof(bool), typeof(ClickToCopy), new PropertyMetadata(false));

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
        {
            return;
        }

        element.ToolTip = string.IsNullOrEmpty(e.NewValue as string) ? null : $"Click to copy  ·  {e.NewValue}";

        if ((bool)element.GetValue(IsAttachedProperty))
        {
            return;
        }

        element.SetValue(IsAttachedProperty, true);
        element.Cursor = Cursors.Hand;
        ToolTipService.SetInitialShowDelay(element, 250);
        element.MouseEnter += (_, _) => SetHover(element, true);
        element.MouseLeave += (_, _) => SetHover(element, false);
        element.MouseLeftButtonUp += (_, args) =>
        {
            var text = GetText(element);
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            if (TrySetClipboard(text))
            {
                Copied?.Invoke(element, text);
            }

            args.Handled = true;
        };
    }

    /// <summary>Soft rounded highlight on hover, without touching the value's own colour (e.g. red/green change).</summary>
    private static void SetHover(FrameworkElement element, bool hover)
    {
        var brush = hover ? Application.Current.TryFindResource("CardHoverBackgroundBrush") as Brush : null;
        switch (element)
        {
            case TextBlock textBlock:
                textBlock.Background = brush;
                break;
            case Border border:
                border.Background = brush ?? Brushes.Transparent;
                break;
            case Control control:
                control.Background = brush;
                break;
        }
    }

    /// <summary>The clipboard can be briefly locked by another app (CLIPBRD_E_CANT_OPEN); retry a few times.</summary>
    private static bool TrySetClipboard(string text)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                Clipboard.SetDataObject(text, copy: true);
                return true;
            }
            catch (ExternalException)  // includes COMException
            {
                Thread.Sleep(40);
            }
        }

        return false;
    }
}
