namespace CPTrace.Core.Models;

public enum AlertCondition
{
    /// <summary>TVL is at or above Threshold (USD).</summary>
    TvlAbove,

    /// <summary>TVL is at or below Threshold (USD).</summary>
    TvlBelow,

    /// <summary>24h TVL change is at or above +Threshold percent. Protocols only (DefiLlama gives chains no 24h change).</summary>
    RisesByPct24h,

    /// <summary>24h TVL change is at or below -Threshold percent. Protocols only.</summary>
    DropsByPct24h,
}

public sealed class AlertRule
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public WatchKind Kind { get; set; }

    /// <summary>Chain slug or protocol slug.</summary>
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public AlertCondition Condition { get; set; }

    /// <summary>USD for TvlAbove/TvlBelow; a positive percentage for the 24h-change conditions.</summary>
    public double Threshold { get; set; }

    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// True while the condition holds after having fired. The rule only fires again after the
    /// condition clears, so a standing condition doesn't re-notify on every poll — and since this is
    /// saved, not after a restart either.
    /// </summary>
    public bool IsTriggered { get; set; }

    public DateTimeOffset? LastTriggeredAt { get; set; }
}
