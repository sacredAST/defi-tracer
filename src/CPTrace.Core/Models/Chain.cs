namespace CPTrace.Core.Models;

public sealed class Chain
{
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public string? TokenSymbol { get; init; }
    public double TvlUsd { get; init; }
    public bool IsEvm { get; init; }
    public long? EvmChainId { get; init; }
}
