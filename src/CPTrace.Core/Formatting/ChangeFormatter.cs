using System.Globalization;

namespace CPTrace.Core.Formatting;

/// <summary>
/// Formats a nullable percent-change value as "▲ +1.52%" / "▼ -3.04%" / "0.00%" / "—" for null.
/// Framework-agnostic so any UI layer (or a test) can use it directly.
/// </summary>
public static class ChangeFormatter
{
    /// <summary>Changes smaller than this display as 0.00, so they're treated as no change.</summary>
    private const double DisplayEpsilon = 0.005;

    public static string FormatPercent(double? value)
    {
        if (value is not double d || double.IsNaN(d))
        {
            return "—";
        }

        return ClassifyDirection(d) switch
        {
            ChangeDirection.Positive => $"▲ +{d.ToString("0.00", CultureInfo.InvariantCulture)}%",
            ChangeDirection.Negative => $"▼ {d.ToString("0.00", CultureInfo.InvariantCulture)}%",
            _ => "0.00%",
        };
    }

    public enum ChangeDirection
    {
        Neutral,
        Positive,
        Negative,
    }

    public static ChangeDirection ClassifyDirection(double? value) => value switch
    {
        >= DisplayEpsilon => ChangeDirection.Positive,
        <= -DisplayEpsilon => ChangeDirection.Negative,
        _ => ChangeDirection.Neutral,
    };
}
