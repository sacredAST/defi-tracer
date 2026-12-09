using System.Globalization;
using CPTrace.Core.Formatting;

namespace CPTrace.Tests.Formatting;

public class TimeAxisScaleTests
{
    [Theory]
    [InlineData(1, "hours")]
    [InlineData(30, "days")]
    [InlineData(90, "days")]
    [InlineData(365, "months")]
    [InlineData(365 * 5, "months")]
    [InlineData(365 * 12, "years")]
    public void ForVisibleSpan_PicksUnitForSpan(int days, string expected)
    {
        Assert.Equal(expected, TimeAxisScale.ForVisibleSpan(TimeSpan.FromDays(days)).Name);
    }

    /// <summary>
    /// The reported bug: a multi-year chart labelled "Mar 2024, Mar 2024, Apr 2024". For every
    /// scale, ticks spaced at its MinStep (the closest the chart is allowed to place them) from
    /// awkward starting points must never produce the same label twice in a row.
    /// </summary>
    [Theory]
    [InlineData("hours")]
    [InlineData("days")]
    [InlineData("months")]
    [InlineData("years")]
    public void AdjacentTicksAtMinStep_NeverRepeatALabel(string name)
    {
        var scale = new[] { TimeAxisScale.Hours, TimeAxisScale.Days, TimeAxisScale.Months, TimeAxisScale.Years }.Single(s => s.Name == name);
        var starts = new[]
        {
            new DateTime(2019, 1, 31, 23, 59, 0), new DateTime(2020, 2, 28, 0, 0, 0), new DateTime(2023, 12, 31, 12, 0, 0),
        };

        foreach (var start in starts)
        {
            string? previous = null;
            for (var i = 0; i < 200; i++)
            {
                var label = start.AddTicks(scale.MinStep.Ticks * i).ToString(scale.LabelFormat, CultureInfo.InvariantCulture);
                Assert.NotEqual(previous, label);
                previous = label;
            }
        }
    }
}
