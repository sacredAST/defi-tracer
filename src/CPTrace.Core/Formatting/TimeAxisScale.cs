namespace CPTrace.Core.Formatting;

/// <summary>
/// Picks a date label format and a minimum tick spacing for a time axis from the span that is
/// currently visible. The pairing guarantees adjacent labels never read the same: a format only
/// shows a field (day / month / year) when ticks are at least one of those units apart, so e.g.
/// "Mar 2024" can't repeat because month labels are never closer than 31 days.
/// </summary>
public static class TimeAxisScale
{
    public readonly record struct Scale(string LabelFormat, TimeSpan MinStep, string Name);

    public static readonly Scale Hours = new("MMM d HH:mm", TimeSpan.FromHours(1), "hours");
    public static readonly Scale Days = new("MMM d", TimeSpan.FromDays(1), "days");
    public static readonly Scale Months = new("MMM yyyy", TimeSpan.FromDays(31), "months");
    public static readonly Scale Years = new("yyyy", TimeSpan.FromDays(366), "years");

    /// <summary>Exact date shown in tooltips, independent of the axis zoom.</summary>
    public const string TooltipDateFormat = "ddd, MMM d, yyyy";

    public static Scale ForVisibleSpan(TimeSpan visible)
    {
        if (visible <= TimeSpan.FromDays(3))
        {
            return Hours;
        }

        if (visible <= TimeSpan.FromDays(200))
        {
            return Days;
        }

        return visible <= TimeSpan.FromDays(365 * 8) ? Months : Years;
    }
}
