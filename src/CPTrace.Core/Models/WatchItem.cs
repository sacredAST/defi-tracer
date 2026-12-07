namespace CPTrace.Core.Models;

public enum WatchKind
{
    Chain,
    Protocol,
}

/// <summary>A starred chain or protocol. <see cref="Key"/> is the chain slug or protocol slug.</summary>
public sealed class WatchItem
{
    public WatchKind Kind { get; set; }

    public string Key { get; set; } = string.Empty;

    /// <summary>Display name as of when it was starred, so the list renders before fresh data arrives.</summary>
    public string Name { get; set; } = string.Empty;
}
