using System.Text.Json.Serialization;

namespace CPTrace.Data.DefiLlama;

internal sealed class ChainDto
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("tokenSymbol")]
    public string? TokenSymbol { get; set; }

    [JsonPropertyName("tvl")]
    public double Tvl { get; set; }

    [JsonPropertyName("chainId")]
    public long? ChainId { get; set; }

    [JsonPropertyName("gecko_id")]
    public string? GeckoId { get; set; }
}

internal sealed class ProtocolDto
{
    [JsonPropertyName("slug")]
    public string? Slug { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("category")]
    public string? Category { get; set; }

    [JsonPropertyName("chains")]
    public List<string>? Chains { get; set; }

    [JsonPropertyName("tvl")]
    public double? Tvl { get; set; }

    [JsonPropertyName("change_1d")]
    public double? Change1d { get; set; }

    [JsonPropertyName("change_7d")]
    public double? Change7d { get; set; }

    [JsonPropertyName("logo")]
    public string? Logo { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("address")]
    public string? Address { get; set; }
}

internal sealed class TvlHistoryPointDto
{
    [JsonPropertyName("date")]
    public long Date { get; set; }

    [JsonPropertyName("tvl")]
    public double Tvl { get; set; }

    [JsonPropertyName("totalLiquidityUSD")]
    public double? TotalLiquidityUsd { get; set; }
}

internal sealed class ProtocolDetailDto
{
    [JsonPropertyName("tvl")]
    public List<TvlHistoryPointDto>? Tvl { get; set; }
}
