using System.Globalization;
using System.Text;
using System.Text.Json;
using CPTrace.Core.Export;

namespace CPTrace.Tests.Export;

public sealed class DataExporterTests : IDisposable
{
    private sealed record Row(int Rank, string Name, double TvlUsd, double? Change, string[] Chains, bool Watched);

    private static readonly ExportColumn<Row>[] Columns =
    {
        new("Rank", "rank", r => r.Rank),
        new("Name", "name", r => r.Name),
        new("TVL (USD)", "tvlUsd", r => r.TvlUsd, 2),
        new("24h change (%)", "change1dPct", r => r.Change, 2),
        new("Chains", "chains", r => r.Chains),
        new("Watched", "watched", r => r.Watched),
    };

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"cptrace-export-test-{Guid.NewGuid():N}");

    public void Dispose() => File.Delete(_path);

    private static ExportDataset<Row> Dataset(params Row[] rows) => new()
    {
        Dataset = "protocols",
        Columns = Columns,
        Rows = rows,
        Filters = new Dictionary<string, string?> { ["search"] = "aa", ["category"] = null },
        ExportedAt = new DateTimeOffset(2026, 12, 6, 17, 46, 36, TimeSpan.Zero),
    };

    [Fact]
    public void Csv_HasBomHumanHeadersCrlfAndFixedDecimals()
    {
        DataExporter.ExportCsv(_path, Dataset(new Row(1, "Aave", 34_512_345_678.456, -1.234, new[] { "Ethereum", "Base" }, true)));

        var bytes = File.ReadAllBytes(_path);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);

        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.Equal(
            "Rank,Name,TVL (USD),24h change (%),Chains,Watched\r\n" +
            "1,Aave,34512345678.46,-1.23,Ethereum; Base,true\r\n",
            text);
    }

    [Fact]
    public void Csv_QuotesFieldsWithCommasOrQuotes_AndLeavesNullsEmpty()
    {
        DataExporter.ExportCsv(_path, Dataset(new Row(2, "Say \"Hi\", Finance", 1, null, Array.Empty<string>(), false)));

        Assert.Equal("2,\"Say \"\"Hi\"\", Finance\",1.00,,,false", File.ReadAllLines(_path)[1]);
    }

    [Fact]
    public void Csv_NeverUsesExponentOrLocaleSeparators()
    {
        var original = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            DataExporter.ExportCsv(_path, Dataset(new Row(1, "Big", 1.2e15, 1.5, Array.Empty<string>(), false)));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }

        Assert.Equal("1,Big,1200000000000000.00,1.50,,false", File.ReadAllLines(_path)[1]);
    }

    [Fact]
    public void Json_HasMetaEnvelopeAndTypedCamelCaseRows()
    {
        DataExporter.ExportJson(_path, Dataset(
            new Row(1, "Lido", 15_840_000_000.129, null, new[] { "Ethereum", "Solana" }, true)));

        using var doc = JsonDocument.Parse(File.ReadAllText(_path));
        var meta = doc.RootElement.GetProperty("meta");
        Assert.Equal("CPTrace", meta.GetProperty("generator").GetString());
        Assert.Equal("DefiLlama", meta.GetProperty("source").GetString());
        Assert.Equal("protocols", meta.GetProperty("dataset").GetString());
        Assert.Equal("2026-12-06T17:46:36Z", meta.GetProperty("exportedAt").GetString());
        Assert.Equal(1, meta.GetProperty("rowCount").GetInt32());
        Assert.Equal("aa", meta.GetProperty("filters").GetProperty("search").GetString());
        Assert.False(meta.GetProperty("filters").TryGetProperty("category", out _));
        Assert.Equal("TVL (USD)", meta.GetProperty("columns")[2].GetProperty("header").GetString());

        var row = doc.RootElement.GetProperty("data")[0];
        Assert.Equal(1, row.GetProperty("rank").GetInt32());
        Assert.Equal(15_840_000_000.13, row.GetProperty("tvlUsd").GetDouble());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("change1dPct").ValueKind);
        Assert.Equal(JsonValueKind.Array, row.GetProperty("chains").ValueKind);
        Assert.Equal("Solana", row.GetProperty("chains")[1].GetString());
        Assert.True(row.GetProperty("watched").GetBoolean());
    }

    [Fact]
    public void SuggestedFileName_IsDatedAndUsesFormatExtension()
    {
        Assert.Equal("cptrace-chains-2026-12-06-1746.csv",
            DataExporter.SuggestedFileName("chains", ExportFormat.Csv, new DateTime(2026, 12, 6, 17, 46, 0)));
        Assert.Equal("cptrace-dexs-2026-01-02-0305.json",
            DataExporter.SuggestedFileName("dexs", ExportFormat.Json, new DateTime(2026, 1, 2, 3, 5, 0)));
    }
}
