using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using CPTrace.Core.Formatting;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LvcPointD = LiveChartsCore.Drawing.LvcPointD;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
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

    // Value formatter per series, read by the hover overlay (series objects are owned by the VMs).
    private static readonly ConditionalWeakTable<ISeries, Func<double, string>> Formatters = new();

    /// <summary>A timeline line; the hover overlay shows its value with <paramref name="valueFormatter"/>.</summary>
    public static LineSeries<DateTimePoint> Line(
        string name, IReadOnlyList<DateTimePoint> values, SKColor color, Func<double, string> valueFormatter, float thickness = 2.5f, bool fill = false)
    {
        var series = new LineSeries<DateTimePoint>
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
        };
        Formatters.AddOrUpdate(series, valueFormatter);
        return series;
    }

    internal static Func<double, string> FormatterFor(ISeries series) =>
        Formatters.TryGetValue(series, out var formatter) ? formatter : v => v.ToString("N2", CultureInfo.CurrentCulture);

    public static Axis ValueAxis(Func<double, string> labeler) => new()
    {
        Labeler = labeler,
        LabelsPaint = AxisLabelPaint,
        SeparatorsPaint = GridPaint,
        TextSize = 12,
    };

    /// <summary>Exact USD for the hover card ("$12,345,678,901"), compact elsewhere.</summary>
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

        // LiveCharts' own tooltip only appears near a hit-tested point and re-animates every time the
        // nearest point changes (the flashing / show-hide). It is replaced by TimelineHoverAdorner:
        // a WPF overlay that follows the mouse anywhere over the plot and never fades.
        chart.TooltipPosition = TooltipPosition.Hidden;
        chart.ZoomMode = ZoomAndPanMode.X;

        var overlay = new TimelineHoverAdorner(chart);

        chart.UpdateStarted += _ =>
        {
            foreach (var axis in chart.XAxes?.OfType<TimeAxis>() ?? Enumerable.Empty<TimeAxis>())
            {
                axis.Adapt();
            }
        };

        // Zoom/pan/data changes move the plot under a still mouse; redraw the overlay after each frame.
        chart.UpdateFinished += _ => chart.Dispatcher.BeginInvoke(overlay.InvalidateVisual, System.Windows.Threading.DispatcherPriority.Render);

        chart.MouseMove += (_, args) => overlay.Track(args.GetPosition(chart));
        chart.MouseLeave += (_, _) => overlay.Track(null);
        chart.MouseDoubleClick += (_, args) =>
        {
            if (args.ChangedButton == MouseButton.Left)
            {
                ResetZoom(chart);
            }
        };

        chart.Loaded += (_, _) => overlay.Attach();
        chart.Unloaded += (_, _) => overlay.Detach();
        if (chart.IsLoaded)
        {
            overlay.Attach();
        }
    }

    public static void ResetZoom(CartesianChart chart)
    {
        foreach (var axis in chart.XAxes?.OfType<Axis>() ?? Enumerable.Empty<Axis>())
        {
            axis.MinLimit = null;
            axis.MaxLimit = null;
        }
    }

    /// <summary>Index of the item whose date is closest to <paramref name="ticks"/> (list sorted by date).</summary>
    internal static int NearestIndex(IReadOnlyList<DateTimePoint> values, double ticks)
    {
        int lo = 0, hi = values.Count - 1;
        while (lo < hi)
        {
            var mid = (lo + hi) / 2;
            if (values[mid].DateTime.Ticks < ticks)
            {
                lo = mid + 1;
            }
            else
            {
                hi = mid;
            }
        }

        if (lo > 0 && Math.Abs(values[lo - 1].DateTime.Ticks - ticks) <= Math.Abs(values[lo].DateTime.Ticks - ticks))
        {
            lo--;
        }

        return lo;
    }
}

/// <summary>
/// Hover read-out drawn over a timeline chart: a vertical guide at the day nearest the mouse,
/// a dot where each series crosses it, and a card with the date and every series' value. Works
/// anywhere over the plot (not only on the line) and stays up while the mouse is over the chart.
/// Not hit-testable, so zoom/pan still go to the chart underneath.
/// </summary>
internal sealed class TimelineHoverAdorner : Adorner
{
    private const double CardPadding = 12;
    private const double RowGap = 6;

    private readonly CartesianChart _chart;
    private AdornerLayer? _layer;
    private Point? _mouse;

    public TimelineHoverAdorner(CartesianChart chart) : base(chart)
    {
        _chart = chart;
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;
    }

    public void Attach()
    {
        if (_layer is not null)
        {
            return;
        }

        _layer = AdornerLayer.GetAdornerLayer(_chart);
        _layer?.Add(this);
    }

    public void Detach()
    {
        _layer?.Remove(this);
        _layer = null;
    }

    public void Track(Point? mouse)
    {
        _mouse = mouse;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (_mouse is not { } mouse || _chart.CoreChart is not { } core)
        {
            return;
        }

        var plotLeft = core.DrawMarginLocation.X;
        var plotTop = core.DrawMarginLocation.Y;
        var plotWidth = core.DrawMarginSize.Width;
        var plotHeight = core.DrawMarginSize.Height;
        if (plotWidth <= 0 || plotHeight <= 0 || mouse.Y < plotTop - 4 || mouse.Y > plotTop + plotHeight + 4)
        {
            return;
        }

        var lines = (_chart.Series ?? Enumerable.Empty<ISeries>())
            .OfType<LineSeries<DateTimePoint>>()
            .Where(s => s.IsVisible && s.Values is IReadOnlyList<DateTimePoint> { Count: > 0 })
            .ToList();
        if (lines.Count == 0)
        {
            return;
        }

        // Snap to the data day nearest the mouse (clamped into the plot), using the first series' dates.
        var mouseX = Math.Clamp(mouse.X, plotLeft, plotLeft + plotWidth);
        var targetTicks = _chart.ScalePixelsToData(new LvcPointD(mouseX, mouse.Y)).X;
        var anchorValues = (IReadOnlyList<DateTimePoint>)lines[0].Values!;
        var anchorDate = anchorValues[TimelineChart.NearestIndex(anchorValues, targetTicks)].DateTime;
        var guideX = _chart.ScaleDataToPixels(new LvcPointD(anchorDate.Ticks, 0)).X;
        if (guideX < plotLeft - 1 || guideX > plotLeft + plotWidth + 1)
        {
            return;  // nearest day is scrolled out of view
        }

        var muted = Resource("AppTextMutedBrush", Brushes.Gray);
        var text = Resource("SystemControlForegroundBaseHighBrush", Brushes.White);
        var cardBg = Resource("AppSidebarBackgroundBrush", Brushes.Black);
        var cardBorder = Resource("AppDividerBrush", Brushes.DimGray);

        // Guide line.
        var guidePen = new Pen(muted, 1) { DashStyle = new DashStyle(new double[] { 3, 3 }, 0) };
        guidePen.Freeze();
        var x = Math.Round(guideX) + 0.5;
        dc.DrawLine(guidePen, new Point(x, plotTop), new Point(x, plotTop + plotHeight));

        // Dots + card rows.
        var rows = new List<(Brush Swatch, string Name, string Value)>();
        foreach (var series in lines)
        {
            var values = (IReadOnlyList<DateTimePoint>)series.Values!;
            var point = values[TimelineChart.NearestIndex(values, anchorDate.Ticks)];
            var color = series.Stroke is SolidColorPaint paint
                ? Color.FromArgb(paint.Color.Alpha, paint.Color.Red, paint.Color.Green, paint.Color.Blue)
                : Colors.SteelBlue;
            var swatch = new SolidColorBrush(color);
            swatch.Freeze();

            if (point.Value is { } value)
            {
                var pixel = _chart.ScaleDataToPixels(new LvcPointD(point.DateTime.Ticks, value));
                if (pixel.Y >= plotTop - 1 && pixel.Y <= plotTop + plotHeight + 1)
                {
                    dc.DrawEllipse(cardBg, new Pen(swatch, 2.5), new Point(pixel.X, pixel.Y), 4.5, 4.5);
                }

                rows.Add((swatch, series.Name ?? string.Empty, TimelineChart.FormatterFor(series)(value)));
            }
            else
            {
                rows.Add((swatch, series.Name ?? string.Empty, "—"));
            }
        }

        DrawCard(dc, anchorDate, rows, guideX, plotLeft, plotTop, plotWidth, text, muted, cardBg, cardBorder);
    }

    private void DrawCard(
        DrawingContext dc, DateTime date, List<(Brush Swatch, string Name, string Value)> rows, double guideX,
        double plotLeft, double plotTop, double plotWidth, Brush text, Brush muted, Brush background, Brush border)
    {
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var family = TextElement.GetFontFamily(_chart);
        var regular = new Typeface(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var bold = new Typeface(family, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

        FormattedText Text(string value, Typeface face, double size, Brush brush) =>
            new(value, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, face, size, brush, dpi);

        var header = Text(date.ToString(TimeAxisScale.TooltipDateFormat, CultureInfo.CurrentCulture), bold, 13, text);
        var rowTexts = rows.Select(r => (r.Swatch, Name: Text(r.Name, regular, 12, muted), Value: Text(r.Value, bold, 13, text))).ToList();

        const double swatchSize = 8, swatchGap = 8, nameValueGap = 18;
        var nameWidth = rowTexts.Count == 0 ? 0 : rowTexts.Max(r => r.Name.Width);
        var valueWidth = rowTexts.Count == 0 ? 0 : rowTexts.Max(r => r.Value.Width);
        var rowHeight = rowTexts.Count == 0 ? 0 : rowTexts.Max(r => Math.Max(r.Name.Height, r.Value.Height));
        var contentWidth = Math.Max(header.Width, swatchSize + swatchGap + nameWidth + nameValueGap + valueWidth);
        var width = contentWidth + (2 * CardPadding);
        var height = CardPadding + header.Height + (rowTexts.Count * (rowHeight + RowGap)) + CardPadding - (rowTexts.Count > 0 ? RowGap : 0) + 6;

        // Right of the guide; flip to the left near the right edge. Pinned to the top of the plot so
        // the card doesn't chase the cursor vertically.
        var left = guideX + 14;
        if (left + width > plotLeft + plotWidth)
        {
            left = guideX - 14 - width;
        }

        left = Math.Max(plotLeft, left);
        var top = plotTop + 8;

        var rect = new Rect(left, top, width, height);
        var shadow = new SolidColorBrush(Color.FromArgb(0x40, 0, 0, 0));
        shadow.Freeze();
        dc.DrawRoundedRectangle(shadow, null, new Rect(rect.X, rect.Y + 3, rect.Width, rect.Height), 10, 10);
        dc.DrawRoundedRectangle(background, new Pen(border, 1), rect, 10, 10);

        var y = top + CardPadding;
        dc.DrawText(header, new Point(left + CardPadding, y));
        y += header.Height + 6;
        foreach (var (swatch, name, value) in rowTexts)
        {
            var rowLeft = left + CardPadding;
            dc.DrawRoundedRectangle(swatch, null, new Rect(rowLeft, y + ((rowHeight - swatchSize) / 2), swatchSize, swatchSize), 2, 2);
            dc.DrawText(name, new Point(rowLeft + swatchSize + swatchGap, y + ((rowHeight - name.Height) / 2)));
            dc.DrawText(value, new Point(left + width - CardPadding - value.Width, y + ((rowHeight - value.Height) / 2)));
            y += rowHeight + RowGap;
        }
    }

    private static Brush Resource(string key, Brush fallback) =>
        Application.Current.TryFindResource(key) as Brush ?? fallback;
}
