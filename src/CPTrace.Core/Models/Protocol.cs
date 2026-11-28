namespace CPTrace.Core.Models;

public sealed class Protocol
{
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public string? Category { get; init; }
    public IReadOnlyList<string> Chains { get; init; } = Array.Empty<string>();
    public double TvlUsd { get; init; }
    public double? Change1dPct { get; init; }
    public double? Change7dPct { get; init; }
    public string? LogoUrl { get; init; }
    public string? Url { get; init; }
}
