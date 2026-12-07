namespace CPTrace.Core.Models;

/// <summary>A stablecoin with its circulating supply (USD-pegged amount) and supply changes.</summary>
public sealed class Stablecoin
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Symbol { get; init; } = string.Empty;

    /// <summary>e.g. peggedUSD, peggedEUR.</summary>
    public string? PegType { get; init; }

    /// <summary>e.g. fiat-backed, crypto-backed, algorithmic.</summary>
    public string? PegMechanism { get; init; }

    public double? Price { get; init; }
    public double CirculatingUsd { get; init; }
    public double? Change1dPct { get; init; }
    public double? Change7dPct { get; init; }
    public double? Change30dPct { get; init; }
    public int ChainCount { get; init; }

    /// <summary>Distance from $1 in percent, for USD-pegged coins with a known price.</summary>
    public double? PegDeviationPct => PegType == "peggedUSD" && Price is double p ? (p - 1) * 100 : null;
}

/// <summary>A yield-bearing pool from DefiLlama's yields API.</summary>
public sealed class YieldPool
{
    public string PoolId { get; init; } = string.Empty;
    public string Chain { get; init; } = string.Empty;
    public string Project { get; init; } = string.Empty;
    public string Symbol { get; init; } = string.Empty;
    public string? PoolMeta { get; init; }
    public double TvlUsd { get; init; }
    public double? Apy { get; init; }
    public double? ApyBase { get; init; }
    public double? ApyReward { get; init; }
    public double? ApyMean30d { get; init; }
    public double? ApyChange7d { get; init; }
    public bool IsStablecoin { get; init; }

    /// <summary>"no" or "yes" (impermanent-loss risk).</summary>
    public string? IlRisk { get; init; }
}

/// <summary>A DEX's trading volume.</summary>
public sealed class DexVolume
{
    public string Slug { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? LogoUrl { get; init; }
    public double Volume24hUsd { get; init; }
    public double Volume7dUsd { get; init; }
    public double Volume30dUsd { get; init; }
    public double? Change1dPct { get; init; }
    public double? Change7dPct { get; init; }
    public IReadOnlyList<string> Chains { get; init; } = Array.Empty<string>();
}

/// <summary>DEX market totals plus the per-DEX breakdown.</summary>
public sealed class DexOverview
{
    public double Total24hUsd { get; init; }
    public double Total7dUsd { get; init; }
    public double? Change1dPct { get; init; }
    public IReadOnlyList<DexVolume> Dexs { get; init; } = Array.Empty<DexVolume>();
}
