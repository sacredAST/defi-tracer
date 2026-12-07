using System.Globalization;
using CPTrace.Core.Formatting;
using CPTrace.Core.Models;

namespace CPTrace.Core.Analytics;

/// <summary>Latest values for one alert target. Change1dPct is null for chains.</summary>
public readonly record struct AlertSnapshot(double TvlUsd, double? Change1dPct);

/// <summary>A rule that just fired, with a human-readable explanation.</summary>
public sealed record AlertFired(AlertRule Rule, string Message, DateTimeOffset At);

public static class AlertEvaluator
{
    public static bool SupportsCondition(WatchKind kind, AlertCondition condition) =>
        kind == WatchKind.Protocol || condition is AlertCondition.TvlAbove or AlertCondition.TvlBelow;

    /// <summary>Whether the condition currently holds; null if there's no data to judge it.</summary>
    public static bool? IsMet(AlertRule rule, AlertSnapshot snapshot) => rule.Condition switch
    {
        AlertCondition.TvlAbove => snapshot.TvlUsd >= rule.Threshold,
        AlertCondition.TvlBelow => snapshot.TvlUsd <= rule.Threshold,
        AlertCondition.RisesByPct24h => snapshot.Change1dPct is double up ? up >= rule.Threshold : null,
        AlertCondition.DropsByPct24h => snapshot.Change1dPct is double down ? down <= -rule.Threshold : null,
        _ => null,
    };

    /// <summary>
    /// Evaluates enabled rules of <paramref name="kind"/> against fresh data and updates each rule's
    /// IsTriggered state in place. Returns only rules that went from not-met to met (edge-triggered);
    /// a rule whose condition clears is re-armed. Rules whose target is missing from
    /// <paramref name="snapshots"/> are left untouched.
    /// </summary>
    public static IReadOnlyList<AlertFired> Evaluate(
        IEnumerable<AlertRule> rules, WatchKind kind, IReadOnlyDictionary<string, AlertSnapshot> snapshots, DateTimeOffset now)
    {
        var fired = new List<AlertFired>();

        foreach (var rule in rules.Where(r => r.IsEnabled && r.Kind == kind))
        {
            if (!snapshots.TryGetValue(rule.Key, out var snapshot) || IsMet(rule, snapshot) is not bool met)
            {
                continue;
            }

            if (met && !rule.IsTriggered)
            {
                rule.IsTriggered = true;
                rule.LastTriggeredAt = now;
                fired.Add(new AlertFired(rule, Describe(rule, snapshot), now));
            }
            else if (!met && rule.IsTriggered)
            {
                rule.IsTriggered = false;
            }
        }

        return fired;
    }

    public static string DescribeRule(AlertRule rule) => rule.Condition switch
    {
        AlertCondition.TvlAbove => $"TVL at or above {CompactNumberFormatter.FormatUsd(rule.Threshold)}",
        AlertCondition.TvlBelow => $"TVL at or below {CompactNumberFormatter.FormatUsd(rule.Threshold)}",
        AlertCondition.RisesByPct24h => $"TVL up {Pct(rule.Threshold)}% or more in 24h",
        AlertCondition.DropsByPct24h => $"TVL down {Pct(rule.Threshold)}% or more in 24h",
        _ => rule.Condition.ToString(),
    };

    private static string Describe(AlertRule rule, AlertSnapshot snapshot) => rule.Condition switch
    {
        AlertCondition.TvlAbove or AlertCondition.TvlBelow =>
            $"{rule.Name} TVL is {CompactNumberFormatter.FormatUsd(snapshot.TvlUsd)} ({DescribeRule(rule)}).",
        _ => $"{rule.Name} TVL moved {ChangeFormatter.FormatPercent(snapshot.Change1dPct)} in 24h ({DescribeRule(rule)}).",
    };

    private static string Pct(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
