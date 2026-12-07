using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace CPTrace.App.Behaviors;

/// <summary>
/// Turns a Button into a dropdown: a left click opens the button's ContextMenu below it.
/// Usage: behaviors:DropDownMenu.IsEnabled="True" plus a Button.ContextMenu.
/// </summary>
public static class DropDownMenu
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(DropDownMenu), new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Button button)
        {
            return;
        }

        button.Click -= OnClick;
        if ((bool)e.NewValue)
        {
            button.Click += OnClick;
        }
    }

    private static void OnClick(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        if (button.ContextMenu is not { } menu)
        {
            return;
        }

        menu.PlacementTarget = button;
        menu.Placement = PlacementMode.Bottom;
        menu.HorizontalOffset = -10; // the menu template has a 10px shadow margin
        menu.DataContext = button.DataContext;
        menu.IsOpen = true;
    }
}
