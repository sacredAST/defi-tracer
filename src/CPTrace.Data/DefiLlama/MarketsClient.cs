using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Models;

namespace CPTrace.Data.DefiLlama;

public sealed class MarketsClient : IMarketsDataProvider
{
    /// <summary>Separate client with a longer timeout: /pools alone is ~10 MB.</summary>
    public const string HttpClientName = "DefiLlamaBulk";

    private readonly IHttpClientFactory _httpClientFactory;

    public MarketsClient(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<IReadOnlyList<Stablecoin>> GetStablecoinsAsync(CancellationToken ct = default)
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);
        var dto = await client.GetFromJsonAsync<StablecoinsResponseDto>("https://stablecoins.llama.fi/stablecoins?includePrices=true", ct);

        return (dto?.PeggedAssets ?? new())
            .Where(a => !string.IsNullOrWhiteSpace(a.Name))
            .Select(a =>
            {
                var now = PeggedTotal(a.Circulating);
                return new Stablecoin
                {
                    Id = a.Id ?? string.Empty,
                    Name = a.Name!,
                    Symbol = a.Symbol ?? string.Empty,
                    PegType = a.PegType,
                    PegMechanism = a.PegMechanism,
                    Price = a.Price,
                    CirculatingUsd = now,
                    Change1dPct = PctChange(now, PeggedTotal(a.CirculatingPrevDay)),
                    Change7dPct = PctChange(now, PeggedTotal(a.CirculatingPrevWeek)),
                    Change30dPct = PctChange(now, PeggedTotal(a.CirculatingPrevMonth)),
                    ChainCount = a.Chains?.Count ?? 0,
                };
            })
            .OrderByDescending(s => s.CirculatingUsd)
            .ToList();
    }

    public async Task<IReadOnlyList<YieldPool>> GetYieldPoolsAsync(double minTvlUsd, CancellationToken ct = default)
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);
        var dto = await client.GetFromJsonAsync<YieldsResponseDto>("https://yields.llama.fi/pools", ct);

        return (dto?.Data ?? new())
            .Where(p => p.TvlUsd >= minTvlUsd && !string.IsNullOrWhiteSpace(p.Pool))
            .Select(p => new YieldPool
            {
                PoolId = p.Pool!,
                Chain = p.Chain ?? string.Empty,
                Project = p.Project ?? string.Empty,
                Symbol = p.Symbol ?? string.Empty,
                PoolMeta = p.PoolMeta,
                TvlUsd = p.TvlUsd,
                Apy = p.Apy,
                ApyBase = p.ApyBase,
                ApyReward = p.ApyReward,
                ApyMean30d = p.ApyMean30d,
                ApyChange7d = p.ApyPct7D,
                IsStablecoin = p.Stablecoin ?? false,
                IlRisk = p.IlRisk,
            })
            .OrderByDescending(p => p.TvlUsd)
            .ToList();
    }

    public async Task<DexOverview> GetDexOverviewAsync(CancellationToken ct = default)
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);
        var dto = await client.GetFromJsonAsync<DexOverviewDto>(
            "https://api.llama.fi/overview/dexs?excludeTotalDataChart=true&excludeTotalDataChartBreakdown=true", ct);

        return new DexOverview
        {
            Total24hUsd = dto?.Total24h ?? 0,
            Total7dUsd = dto?.Total7d ?? 0,
            Change1dPct = dto?.Change1d,
            Dexs = (dto?.Protocols ?? new())
                .Where(p => (p.Total24h ?? 0) > 0 && !string.IsNullOrWhiteSpace(p.Name))
                .Select(p => new DexVolume
                {
                    Slug = p.Slug ?? p.Name!,
                    Name = p.DisplayName ?? p.Name!,
                    LogoUrl = p.Logo,
                    Volume24hUsd = p.Total24h ?? 0,
                    Volume7dUsd = p.Total7d ?? 0,
                    Volume30dUsd = p.Total30d ?? 0,
                    Change1dPct = p.Change1d,
                    Change7dPct = p.Change7d,
                    Chains = p.Chains ?? new List<string>(),
                })
                .OrderByDescending(d => d.Volume24hUsd)
                .ToList(),
        };
    }

    /// <summary>Sum of all pegged denominations (peggedUSD, peggedEUR, …) in a circulating object.</summary>
    private static double PeggedTotal(Dictionary<string, JsonElement>? amounts) =>
        amounts?.Values.Where(v => v.ValueKind == JsonValueKind.Number).Sum(v => v.GetDouble()) ?? 0;

    private static double? PctChange(double now, double before) => before > 0 ? (now / before - 1) * 100 : null;

    private sealed class StablecoinsResponseDto
    {
        [JsonPropertyName("peggedAssets")] public List<StablecoinDto>? PeggedAssets { get; set; }
    }

    private sealed class StablecoinDto
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("symbol")] public string? Symbol { get; set; }
        [JsonPropertyName("pegType")] public string? PegType { get; set; }
        [JsonPropertyName("pegMechanism")] public string? PegMechanism { get; set; }
        [JsonPropertyName("price")] public double? Price { get; set; }
        [JsonPropertyName("circulating")] public Dictionary<string, JsonElement>? Circulating { get; set; }
        [JsonPropertyName("circulatingPrevDay")] public Dictionary<string, JsonElement>? CirculatingPrevDay { get; set; }
        [JsonPropertyName("circulatingPrevWeek")] public Dictionary<string, JsonElement>? CirculatingPrevWeek { get; set; }
        [JsonPropertyName("circulatingPrevMonth")] public Dictionary<string, JsonElement>? CirculatingPrevMonth { get; set; }
        [JsonPropertyName("chains")] public List<string>? Chains { get; set; }
    }

    private sealed class YieldsResponseDto
    {
        [JsonPropertyName("data")] public List<YieldPoolDto>? Data { get; set; }
    }

    private sealed class YieldPoolDto
    {
        [JsonPropertyName("pool")] public string? Pool { get; set; }
        [JsonPropertyName("chain")] public string? Chain { get; set; }
        [JsonPropertyName("project")] public string? Project { get; set; }
        [JsonPropertyName("symbol")] public string? Symbol { get; set; }
        [JsonPropertyName("poolMeta")] public string? PoolMeta { get; set; }
        [JsonPropertyName("tvlUsd")] public double TvlUsd { get; set; }
        [JsonPropertyName("apy")] public double? Apy { get; set; }
        [JsonPropertyName("apyBase")] public double? ApyBase { get; set; }
        [JsonPropertyName("apyReward")] public double? ApyReward { get; set; }
        [JsonPropertyName("apyMean30d")] public double? ApyMean30d { get; set; }
        [JsonPropertyName("apyPct7D")] public double? ApyPct7D { get; set; }
        [JsonPropertyName("stablecoin")] public bool? Stablecoin { get; set; }
        [JsonPropertyName("ilRisk")] public string? IlRisk { get; set; }
    }

    private sealed class DexOverviewDto
    {
        [JsonPropertyName("total24h")] public double? Total24h { get; set; }
        [JsonPropertyName("total7d")] public double? Total7d { get; set; }
        [JsonPropertyName("change_1d")] public double? Change1d { get; set; }
        [JsonPropertyName("protocols")] public List<DexDto>? Protocols { get; set; }
    }

    private sealed class DexDto
    {
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("displayName")] public string? DisplayName { get; set; }
        [JsonPropertyName("slug")] public string? Slug { get; set; }
        [JsonPropertyName("logo")] public string? Logo { get; set; }
        [JsonPropertyName("total24h")] public double? Total24h { get; set; }
        [JsonPropertyName("total7d")] public double? Total7d { get; set; }
        [JsonPropertyName("total30d")] public double? Total30d { get; set; }
        [JsonPropertyName("change_1d")] public double? Change1d { get; set; }
        [JsonPropertyName("change_7d")] public double? Change7d { get; set; }
        [JsonPropertyName("chains")] public List<string>? Chains { get; set; }
    }
}
