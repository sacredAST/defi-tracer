using CPTrace.Core.Analytics;
using CPTrace.Core.Models;

namespace CPTrace.Tests.Analytics;

public class TvlSeriesMathTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 0, 0, 0, TimeSpan.Zero);

    private static TvlPoint Point(int daysAgo, double tvl) => new(Now.AddDays(-daysAgo), tvl);

    [Fact]
    public void Slice_KeepsOnlyPointsInsideTheRange_InTimeOrder()
    {
        var points = new[] { Point(10, 3), Point(100, 1), Point(40, 2), Point(1, 4) };

        var sliced = TvlSeriesMath.Slice(points, CompareRange.Days30, Now);

        Assert.Equal(new double[] { 3, 4 }, sliced.Select(p => p.TvlUsd));
    }

    [Fact]
    public void Slice_All_KeepsEverythingSorted()
    {
        var points = new[] { Point(10, 3), Point(400, 1), Point(40, 2) };

        var sliced = TvlSeriesMath.Slice(points, CompareRange.All, Now);

        Assert.Equal(new double[] { 1, 2, 3 }, sliced.Select(p => p.TvlUsd));
    }

    [Fact]
    public void ToPercentChange_IsRelativeToFirstPoint()
    {
        var pct = TvlSeriesMath.ToPercentChange(new[] { Point(3, 200), Point(2, 300), Point(1, 100) });

        Assert.Equal(new double[] { 0, 50, -50 }, pct.Select(p => Math.Round(p.TvlUsd, 6)));
    }

    [Fact]
    public void ToPercentChange_SkipsLeadingZeroBaseline()
    {
        var pct = TvlSeriesMath.ToPercentChange(new[] { Point(4, 0), Point(3, 0), Point(2, 50), Point(1, 75) });

        Assert.Equal(2, pct.Count);
        Assert.Equal(new double[] { 0, 50 }, pct.Select(p => Math.Round(p.TvlUsd, 6)));
    }

    [Fact]
    public void ToPercentChange_AllZeroSeries_ReturnsEmpty()
    {
        Assert.Empty(TvlSeriesMath.ToPercentChange(new[] { Point(2, 0), Point(1, 0) }));
    }
}
