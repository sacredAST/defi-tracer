using System.Globalization;

namespace CPTrace.Core.Formatting;

/// <summary>
/// Formats raw USD amounts as compact strings ($77.81B, $450.2M, $12.3K) instead of
/// full digit groups. Framework-agnostic so any UI layer (or a test) can use it directly.
/// </summary>
public static class CompactNumberFormatter
{
    public static string FormatUsd(double value)
    {
        var sign = value < 0 ? "-" : string.Empty;
        var abs = Math.Abs(value);

        var (divisor, suffix) = abs switch
        {
            >= 1_000_000_000_000 => (1_000_000_000_000d, "T"),
            >= 1_000_000_000 => (1_000_000_000d, "B"),
            >= 1_000_000 => (1_000_000d, "M"),
            >= 1_000 => (1_000d, "K"),
            _ => (1d, string.Empty),
        };

        var scaled = abs / divisor;
        var formatted = suffix.Length > 0
            ? scaled.ToString("0.##", CultureInfo.InvariantCulture)
            : scaled.ToString("0", CultureInfo.InvariantCulture);

        return $"{sign}${formatted}{suffix}";
    }
}
