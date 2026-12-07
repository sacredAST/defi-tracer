using System.Text.Json;
using CPTrace.Core.Models;

namespace CPTrace.Tests.Models;

public class AppSettingsTests
{
    [Fact]
    public void MarketsRefresh_DefaultsToFifteenMinutes()
    {
        Assert.Equal(15, new AppSettings().MarketsRefreshMinutes);
    }

    [Theory]
    [InlineData(15, 15)]
    [InlineData(30, 30)]
    [InlineData(0, 15)]
    [InlineData(-5, 15)]
    [InlineData(20, 15)]
    [InlineData(25, 30)]
    [InlineData(120, 30)]
    public void NormalizeMarketsRefreshMinutes_SnapsToOfferedOption(int stored, int expected)
    {
        Assert.Equal(expected, AppSettings.NormalizeMarketsRefreshMinutes(stored));
    }

    [Fact]
    public void MarketsRefresh_RoundTripsThroughJson_AndOldFilesGetDefault()
    {
        var roundTripped = JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(new AppSettings { MarketsRefreshMinutes = 30 }))!;
        Assert.Equal(30, roundTripped.MarketsRefreshMinutes);

        // A settings.json written before this option existed.
        var legacy = JsonSerializer.Deserialize<AppSettings>("{\"TvlRefreshSeconds\":300}")!;
        Assert.Equal(15, legacy.MarketsRefreshMinutes);
    }
}
