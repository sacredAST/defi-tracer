using CPTrace.Core.Analytics;
using CPTrace.Core.Models;

namespace CPTrace.Tests.Analytics;

public class AlertEvaluatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private static AlertRule Rule(AlertCondition condition, double threshold, WatchKind kind = WatchKind.Protocol) =>
        new() { Kind = kind, Key = "aave-v3", Name = "Aave V3", Condition = condition, Threshold = threshold };

    private static Dictionary<string, AlertSnapshot> Data(double tvl, double? change = null) =>
        new(StringComparer.OrdinalIgnoreCase) { ["aave-v3"] = new AlertSnapshot(tvl, change) };

    [Fact]
    public void Fires_WhenConditionBecomesTrue()
    {
        var rule = Rule(AlertCondition.TvlBelow, 10e9);

        var fired = AlertEvaluator.Evaluate(new[] { rule }, WatchKind.Protocol, Data(9e9), Now);

        var alert = Assert.Single(fired);
        Assert.True(rule.IsTriggered);
        Assert.Equal(Now, rule.LastTriggeredAt);
        Assert.Contains("$9B", alert.Message);
    }

    [Fact]
    public void DoesNotRefire_WhileConditionKeepsHolding()
    {
        var rule = Rule(AlertCondition.TvlBelow, 10e9);
        AlertEvaluator.Evaluate(new[] { rule }, WatchKind.Protocol, Data(9e9), Now);

        var second = AlertEvaluator.Evaluate(new[] { rule }, WatchKind.Protocol, Data(8e9), Now.AddMinutes(5));

        Assert.Empty(second);
    }

    [Fact]
    public void RearmsAfterConditionClears_ThenFiresAgain()
    {
        var rule = Rule(AlertCondition.TvlBelow, 10e9);
        AlertEvaluator.Evaluate(new[] { rule }, WatchKind.Protocol, Data(9e9), Now);

        AlertEvaluator.Evaluate(new[] { rule }, WatchKind.Protocol, Data(11e9), Now.AddMinutes(5));
        Assert.False(rule.IsTriggered);

        var again = AlertEvaluator.Evaluate(new[] { rule }, WatchKind.Protocol, Data(9.5e9), Now.AddMinutes(10));
        Assert.Single(again);
    }

    [Theory]
    [InlineData(AlertCondition.DropsByPct24h, 10, -12.5, true)]
    [InlineData(AlertCondition.DropsByPct24h, 10, -9.9, false)]
    [InlineData(AlertCondition.DropsByPct24h, 10, 15, false)]
    [InlineData(AlertCondition.RisesByPct24h, 5, 5, true)]
    [InlineData(AlertCondition.RisesByPct24h, 5, -20, false)]
    public void ChangeConditions_CompareAgainstSignedThreshold(AlertCondition condition, double threshold, double change, bool expected)
    {
        Assert.Equal(expected, AlertEvaluator.IsMet(Rule(condition, threshold), new AlertSnapshot(1e9, change)));
    }

    [Fact]
    public void ChangeCondition_WithNoChangeData_IsUndecidedAndLeavesStateAlone()
    {
        var rule = Rule(AlertCondition.DropsByPct24h, 10);
        rule.IsTriggered = true;

        var fired = AlertEvaluator.Evaluate(new[] { rule }, WatchKind.Protocol, Data(1e9, change: null), Now);

        Assert.Empty(fired);
        Assert.True(rule.IsTriggered);
    }

    [Fact]
    public void IgnoresDisabledRules_OtherKinds_AndMissingTargets()
    {
        var disabled = Rule(AlertCondition.TvlAbove, 1);
        disabled.IsEnabled = false;
        var chainRule = Rule(AlertCondition.TvlAbove, 1, WatchKind.Chain);
        var missing = Rule(AlertCondition.TvlAbove, 1);
        missing.Key = "not-listed";

        var fired = AlertEvaluator.Evaluate(new[] { disabled, chainRule, missing }, WatchKind.Protocol, Data(5e9), Now);

        Assert.Empty(fired);
    }

    [Theory]
    [InlineData(WatchKind.Chain, AlertCondition.TvlAbove, true)]
    [InlineData(WatchKind.Chain, AlertCondition.DropsByPct24h, false)]
    [InlineData(WatchKind.Protocol, AlertCondition.DropsByPct24h, true)]
    public void SupportsCondition_RestrictsChangeRulesToProtocols(WatchKind kind, AlertCondition condition, bool expected)
    {
        Assert.Equal(expected, AlertEvaluator.SupportsCondition(kind, condition));
    }
}
