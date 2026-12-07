using CPTrace.Core.Models;

namespace CPTrace.Core.Abstractions;

/// <summary>Persisted TVL alert rules. Rules are mutable; call SaveAsync after changing their state.</summary>
public interface IAlertStore
{
    event EventHandler? AlertRulesChanged;

    IReadOnlyList<AlertRule> GetAlertRules();

    Task AddAlertRuleAsync(AlertRule rule, CancellationToken ct = default);

    Task RemoveAlertRuleAsync(Guid id, CancellationToken ct = default);

    /// <summary>Persists in-place edits (enabled flag, triggered state) and raises AlertRulesChanged.</summary>
    Task SaveAlertRulesAsync(CancellationToken ct = default);
}
