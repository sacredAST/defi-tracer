namespace CPTrace.Core.Models;

public enum HealthStatus
{
    Unknown,
    Online,
    Slow,
    Down,
}

public sealed class ChainHealth
{
    public required string ChainSlug { get; init; }
    public required string EndpointUrl { get; init; }
    public HealthStatus Status { get; init; } = HealthStatus.Unknown;
    public long? LatencyMs { get; init; }
    public long? BlockNumber { get; init; }
    public DateTimeOffset CheckedAt { get; init; }
    public string? Error { get; init; }
}
