using System.Net.Http.Json;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Models;

namespace CPTrace.Data.DefiLlama;

public sealed class DefiLlamaClient : ITvlDataProvider
{
    public const string HttpClientName = "DefiLlama";
    private const string BaseUrl = "https://api.llama.fi";

    private readonly IHttpClientFactory _httpClientFactory;

    public DefiLlamaClient(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<IReadOnlyList<Chain>> GetChainsAsync(CancellationToken ct = default)
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);
        var dtos = await client.GetFromJsonAsync<List<ChainDto>>($"{BaseUrl}/chains", ct)
            ?? new List<ChainDto>();

        return dtos
            .Where(d => !string.IsNullOrWhiteSpace(d.Name))
            .Select(d => new Chain
            {
                Slug = d.Name!,
                Name = d.Name!,
                TokenSymbol = d.TokenSymbol,
                TvlUsd = d.Tvl,
                IsEvm = d.ChainId.HasValue,
                EvmChainId = d.ChainId,
            })
            .OrderByDescending(c => c.TvlUsd)
            .ToList();
    }

    public async Task<IReadOnlyList<Protocol>> GetProtocolsAsync(CancellationToken ct = default)
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);
        var dtos = await client.GetFromJsonAsync<List<ProtocolDto>>($"{BaseUrl}/protocols", ct)
            ?? new List<ProtocolDto>();

        return dtos
            .Where(d => !string.IsNullOrWhiteSpace(d.Slug) && !string.IsNullOrWhiteSpace(d.Name))
            .Select(d => new Protocol
            {
                Slug = d.Slug!,
                Name = d.Name!,
                Category = d.Category,
                Chains = d.Chains ?? new List<string>(),
                TvlUsd = d.Tvl ?? 0,
                Change1dPct = d.Change1d,
                Change7dPct = d.Change7d,
                LogoUrl = d.Logo,
                Url = d.Url,
                ContractAddress = d.Address,
            })
            .OrderByDescending(p => p.TvlUsd)
            .ToList();
    }

    public async Task<IReadOnlyList<TvlPoint>> GetProtocolHistoryAsync(string protocolSlug, CancellationToken ct = default)
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);
        var dto = await client.GetFromJsonAsync<ProtocolDetailDto>(
            $"{BaseUrl}/protocol/{Uri.EscapeDataString(protocolSlug)}", ct);

        if (dto?.Tvl is null)
        {
            return Array.Empty<TvlPoint>();
        }

        return dto.Tvl
            .Select(p => new TvlPoint(DateTimeOffset.FromUnixTimeSeconds(p.Date), p.TotalLiquidityUsd ?? p.Tvl))
            .OrderBy(p => p.Timestamp)
            .ToList();
    }

    public async Task<IReadOnlyList<TvlPoint>> GetChainHistoryAsync(string chainSlug, CancellationToken ct = default)
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);
        var dtos = await client.GetFromJsonAsync<List<TvlHistoryPointDto>>(
            $"{BaseUrl}/v2/historicalChainTvl/{Uri.EscapeDataString(chainSlug)}", ct)
            ?? new List<TvlHistoryPointDto>();

        return dtos
            .Select(p => new TvlPoint(DateTimeOffset.FromUnixTimeSeconds(p.Date), p.Tvl))
            .OrderBy(p => p.Timestamp)
            .ToList();
    }
}
