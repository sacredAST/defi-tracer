using CPTrace.Core.Models;

namespace CPTrace.Core.Analytics;

public enum CompareRange
{
    Days30,
    Days90,
    Year1,
    All,
}

public enum CompareMode
{
    /// <summary>Plot raw TVL in USD.</summary>
    Usd,

    /// <summary>Plot % change from each series' first value in the range, so different-sized series share one scale.</summary>
    Percent,
}

/// <summary>Range slicing and normalization for TVL time series (used by the Compare page).</summary>
public static class TvlSeriesMath
{
    public static DateTimeOffset? RangeStart(CompareRange range, DateTimeOffset now) => range switch
    {
        CompareRange.Days30 => now.AddDays(-30),
        CompareRange.Days90 => now.AddDays(-90),
        CompareRange.Year1 => now.AddYears(-1),
        _ => null,
    };

    /// <summary>Points on or after the range start, in timestamp order.</summary>
    public static IReadOnlyList<TvlPoint> Slice(IEnumerable<TvlPoint> points, CompareRange range, DateTimeOffset now)
    {
        var start = RangeStart(range, now);
        return points
            .Where(p => start is null || p.Timestamp >= start)
            .OrderBy(p => p.Timestamp)
            .ToList();
    }

    /// <summary>
    /// Converts a series to % change from its first positive value. Points before that baseline
    /// are dropped, since a 0 (or missing-data) baseline would make every later point infinite.
    /// </summary>
    public static IReadOnlyList<TvlPoint> ToPercentChange(IReadOnlyList<TvlPoint> points)
    {
        var baselineIndex = -1;
        for (var i = 0; i < points.Count; i++)
        {
            if (points[i].TvlUsd > 0)
            {
                baselineIndex = i;
                break;
            }
        }

        if (baselineIndex < 0)
        {
            return Array.Empty<TvlPoint>();
        }

        var baseline = points[baselineIndex].TvlUsd;
        var result = new List<TvlPoint>(points.Count - baselineIndex);
        for (var i = baselineIndex; i < points.Count; i++)
        {
            result.Add(points[i] with { TvlUsd = (points[i].TvlUsd / baseline - 1) * 100 });
        }

        return result;
    }
}
