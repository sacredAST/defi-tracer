namespace CPTrace.Core.Models;

public enum ContractRecordKind
{
    Chain,
    Protocol,
}

/// <summary>
/// A local snapshot of one chain/protocol's identifying "contract source" info, persisted to
/// disk so the app has a last-known-good record even offline, and so repeated online refreshes
/// can detect whether anything about the chain/protocol's identity actually changed.
/// </summary>
public sealed class ContractRecord
{
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public required ContractRecordKind Kind { get; init; }

    /// <summary>EVM chain id for a Chain record, governance/TVL-token contract address for a Protocol record.</summary>
    public string? Identifier { get; init; }

    public double TvlUsd { get; init; }

    /// <summary>When this record was last confirmed against online data (bumped on every successful poll).</summary>
    public DateTimeOffset LastSyncedUtc { get; init; }

    /// <summary>When Name/Identifier was last actually different from the previously stored snapshot.</summary>
    public DateTimeOffset LastChangedUtc { get; init; }
}
