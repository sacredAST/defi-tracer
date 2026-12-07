using System.Globalization;

namespace CPTrace.Core.Formatting;

/// <summary>Parses user-typed amounts such as "500M", "$1.2B", "250,000" or "3.5%".</summary>
public static class CompactNumberParser
{
    public static bool TryParse(string? text, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var s = text.Trim().Replace("$", string.Empty).Replace("%", string.Empty).Replace(",", string.Empty).Replace(" ", string.Empty);
        if (s.Length == 0)
        {
            return false;
        }

        var multiplier = char.ToUpperInvariant(s[^1]) switch
        {
            'K' => 1e3,
            'M' => 1e6,
            'B' => 1e9,
            'T' => 1e12,
            _ => 1d,
        };

        if (multiplier != 1d)
        {
            s = s[..^1];
        }

        if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || double.IsNaN(number) || double.IsInfinity(number))
        {
            return false;
        }

        value = number * multiplier;
        return true;
    }
}
