using CPTrace.Core.Formatting;

namespace CPTrace.Tests.Formatting;

public class ChangeFormatterTests
{
    [Fact]
    public void FormatPercent_ReturnsDashForNull()
    {
        Assert.Equal("—", ChangeFormatter.FormatPercent(null));
    }

    [Fact]
    public void FormatPercent_PrefixesPositiveWithUpArrowAndPlusSign()
    {
        Assert.Equal("▲ +1.52%", ChangeFormatter.FormatPercent(1.523));
    }

    [Fact]
    public void FormatPercent_PrefixesNegativeWithDownArrowAndMinusSign()
    {
        Assert.Equal("▼ -3.04%", ChangeFormatter.FormatPercent(-3.041));
    }

    [Fact]
    public void FormatPercent_ZeroHasNoArrowOrSign()
    {
        Assert.Equal("0.00%", ChangeFormatter.FormatPercent(0));
    }

    [Theory]
    [InlineData(-0.004)]
    [InlineData(0.0049)]
    public void FormatPercent_ChangesThatRoundToZeroShowAsPlainZero(double value)
    {
        // Previously -0.004 rendered as a red "▼ -0.00%".
        Assert.Equal("0.00%", ChangeFormatter.FormatPercent(value));
        Assert.Equal(ChangeFormatter.ChangeDirection.Neutral, ChangeFormatter.ClassifyDirection(value));
    }

    [Theory]
    [InlineData(1.5d, ChangeFormatter.ChangeDirection.Positive)]
    [InlineData(-1.5d, ChangeFormatter.ChangeDirection.Negative)]
    [InlineData(0.005d, ChangeFormatter.ChangeDirection.Positive)]
    [InlineData(0d, ChangeFormatter.ChangeDirection.Neutral)]
    [InlineData(null, ChangeFormatter.ChangeDirection.Neutral)]
    public void ClassifyDirection_MatchesSign(double? input, ChangeFormatter.ChangeDirection expected)
    {
        Assert.Equal(expected, ChangeFormatter.ClassifyDirection(input));
    }
}
