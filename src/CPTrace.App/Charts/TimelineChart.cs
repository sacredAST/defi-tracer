using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using CPTrace.Core.Formatting;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.Painting.Effects;
using LiveChartsCore.SkiaSharpView.WPF;
using SkiaSharp;

namespace CPTrace.App.Charts;

/// <summary>
/// X axis for daily time series. Its label format and minimum tick spacing follow the span that
/// is currently visible (see <see cref="TimeAxisScale"/>), so zooming in shows days and zooming
/// out shows months or years — and the same label never appears twice in a row.
/// </summary>
public sealed class TimeAxis : Axis
{
    private TimeAxisScale.Scale _scale = TimeAxisScale.Months;

    public TimeAxis()
    {
        Labeler = value => Format(value, _scale.LabelFormat);
        MinStep = _scale.MinStep.Ticks;
        LabelsPaint = TimelineChart.AxisLabelPaint;
        SeparatorsPaint = TimelineChart.GridPaint;
        CrosshairPaint = TimelineChart.CrosshairPaint;
        CrosshairSnapEnabled = true;
        TextSize = 12;
    }

    /// <summary>Full data range (ticks), used while the chart hasn't measured its own bounds yet.</summary>
    public double DataMinTicks { get; set; }

    public double DataMaxTicks { get; set; }

    public void SetDataRange(DateTime min, DateTime max)
    {
        DataMinTicks = min.Ticks;
        DataMaxTicks = max.Ticks;
        Adapt();
    }

    /// <summary>Re-picks the scale for the visible (possibly zoomed) range. Cheap; no-op if unchanged.</summary>
    public void Adapt()
    {
        var min = MinLimit ?? DataMinTicks;
        var max = MaxLimit ?? DataMaxTicks;
        if (max <= min)
        {
            return;
        }

        var scale = TimeAxisScale.ForVisibleSpan(TimeSpan.FromTicks((long)(max - min)));
        if (scale == _scale)
        {
            return;
        }

        _scale = scale;
        MinStep = scale.MinStep.Ticks;  // property change re-measures the chart once
    }

    private static string Format(double ticks, string format)
    {
        if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
        {
            return string.Empty;
        }

        return new DateTime((long)ticks).ToString(format, CultureInfo.CurrentCulture);
    }
}

/// <summary>Shared look and behaviour for the TVL timeline charts (chain/protocol detail, Compare).</summary>
public static class TimelineChart
{
    internal static readonly SolidColorPaint AxisLabelPaint = new(new SKColor(0x8B, 0x94, 0xA7));
    internal static readonly SolidColorPaint GridPaint = new(new SKColor(0x80, 0x88, 0x99, 0x26));
    internal static readonly SolidColorPaint CrosshairPaint = new(new SKColor(0x8B, 0x94, 0xA7, 0xB0), 1)
    {
        PathEffect = new DashEffect(new float[] { 4, 4 }),
    };

    /// <summary>A timeline line whose tooltip reads "Tue, Mar 4, 2025" + the formatted value.</summary>
    public static LineSeries<DateTimePoint> Line(
        string name, IReadOnlyList<DateTimePoint> values, SKColor color, Func<double, string> valueFormatter, float thickness = 2.5f, bool fill = false)
    {
        return new LineSeries<DateTimePoint>
        {
            Name = name,
            Values = values,
            Stroke = new SolidColorPaint(color, thickness),
            Fill = fill
                ? new LinearGradientPaint(
                    new[] { color.WithAlpha(0x55), color.WithAlpha(0x00) },
                    new SKPoint(0.5f, 0), new SKPoint(0.5f, 1))
                : null,
            GeometrySize = 0,
            LineSmoothness = 0,
            XToolTipLabelFormatter = p => p.Model is { } m ? m.DateTime.ToString(TimeAxisScale.TooltipDateFormat, CultureInfo.CurrentCulture) : string.Empty,
            YToolTipLabelFormatter = p => p.Model?.Value is { } v ? valueFormatter(v) : "—",
        };
    }

    public static Axis ValueAxis(Func<double, string> labeler) => new()
    {
        Labeler = labeler,
        LabelsPaint = AxisLabelPaint,
        SeparatorsPaint = GridPaint,
        TextSize = 12,
    };

    /// <summary>Exact USD for tooltips ("$12,345,678,901"), compact elsewhere.</summary>
    public static string FormatUsdExact(double value) => value.ToString("$#,##0", CultureInfo.InvariantCulture);

    // ---- Attached behaviour: <lvc:CartesianChart charts:TimelineChart.IsTimeline="True" /> ----

    public static readonly DependencyProperty IsTimelineProperty = DependencyProperty.RegisterAttached(
        "IsTimeline", typeof(bool), typeof(TimelineChart), new PropertyMetadata(false, OnIsTimelineChanged));

    public static bool GetIsTimeline(DependencyObject d) => (bool)d.GetValue(IsTimelineProperty);

    public static void SetIsTimeline(DependencyObject d, bool value) => d.SetValue(IsTimelineProperty, value);

    private static void OnIsTimelineChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not CartesianChart chart || e.NewValue is not true)
        {
            return;
        }

        // Hover anywhere above a date to see that day's value(s); wheel zooms the timeline, drag pans.
        // TakeClosest: one row per series (plain CompareOnlyX listed neighbouring days too).
        chart.FindingStrategy = FindingStrategy.CompareOnlyXTakeClosest;
        chart.TooltipPosition = TooltipPosition.Top;
        chart.ZoomMode = ZoomAndPanMode.X;
        chart.TooltipTextSize = 13;
        ApplyTooltipTheme(chart);

        chart.UpdateStarted += _ =>
        {
            if (chart.XAxes is null)
            {
                return;
            }

            foreach (var axis in chart.XAxes.OfType<TimeAxis>())
            {
                axis.Adapt();
            }
        };

        chart.MouseDoubleClick += (_, args) =>
        {
            if (args.ChangedButton == MouseButton.Left)
            {
                ResetZoom(chart);
            }
        };

        // Follow light/dark switches while the chart is on screen (subscribed only while loaded,
        // so the static ThemeManager event never keeps a closed page's chart alive).
        void OnThemeChanged(ModernWpf.ThemeManager sender, object args) =>
            chart.Dispatcher.BeginInvoke(() => ApplyTooltipTheme(chart), System.Windows.Threading.DispatcherPriority.Background);

        chart.Loaded += (_, _) =>
        {
            ApplyTooltipTheme(chart);
            ModernWpf.ThemeManager.Current.ActualApplicationThemeChanged -= OnThemeChanged;
            ModernWpf.ThemeManager.Current.ActualApplicationThemeChanged += OnThemeChanged;
        };
        chart.Unloaded += (_, _) => ModernWpf.ThemeManager.Current.ActualApplicationThemeChanged -= OnThemeChanged;
    }

    public static void ResetZoom(CartesianChart chart)
    {
        foreach (var axis in chart.XAxes?.OfType<Axis>() ?? Enumerable.Empty<Axis>())
        {
            axis.MinLimit = null;
            axis.MaxLimit = null;
        }
    }

    /// <summary>Tooltip card uses the app's sidebar/card colours so it matches the current theme.</summary>
    public static void ApplyTooltipTheme(CartesianChart chart)
    {
        var background = ToSk(Application.Current.TryFindResource("AppSidebarBackgroundBrush"), new SKColor(0x12, 0x17, 0x22));
        var text = ToSk(Application.Current.TryFindResource("SystemControlForegroundBaseHighBrush"), SKColors.White);
        chart.TooltipBackgroundPaint = new SolidColorPaint(background.WithAlpha(0xF2));
        chart.TooltipTextPaint = new SolidColorPaint(text);
    }

    private static SKColor ToSk(object? resource, SKColor fallback) =>
        resource is SolidColorBrush b ? new SKColor(b.Color.R, b.Color.G, b.Color.B, b.Color.A) : fallback;
}
