using CPTrace.Core.Formatting;

namespace CPTrace.Tests.Formatting;

public class CompactNumberParserTests
{
    [Theory]
    [InlineData("500M", 500e6)]
    [InlineData("$1.2B", 1.2e9)]
    [InlineData("1.2b", 1.2e9)]
    [InlineData("250,000", 250_000)]
    [InlineData(" 75 k ", 75_000)]
    [InlineData("3T", 3e12)]
    [InlineData("12.5%", 12.5)]
    [InlineData("10", 10)]
    public void Parses(string input, double expected)
    {
        Assert.True(CompactNumberParser.TryParse(input, out var value));
        Assert.Equal(expected, value, 6);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("M")]
    [InlineData("$")]
    [InlineData("1.2.3B")]
    public void RejectsGarbage(string? input)
    {
        Assert.False(CompactNumberParser.TryParse(input, out _));
    }
}
