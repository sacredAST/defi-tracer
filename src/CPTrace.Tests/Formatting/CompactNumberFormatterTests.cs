using CPTrace.Core.Formatting;

namespace CPTrace.Tests.Formatting;

public class CompactNumberFormatterTests
{
    [Theory]
    [InlineData(0, "$0")]
    [InlineData(999, "$999")]
    [InlineData(1_000, "$1K")]
    [InlineData(1_500, "$1.5K")]
    [InlineData(450_200_000, "$450.2M")]
    [InlineData(77_810_026_147, "$77.81B")]
    [InlineData(1_000_000_000_000, "$1T")]
    public void FormatUsd_ProducesExpectedCompactString(double input, string expected)
    {
        Assert.Equal(expected, CompactNumberFormatter.FormatUsd(input));
    }

    [Fact]
    public void FormatUsd_HandlesNegativeValues()
    {
        Assert.Equal("-$1.5K", CompactNumberFormatter.FormatUsd(-1500));
    }
}
