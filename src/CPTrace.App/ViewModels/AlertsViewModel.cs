using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CPTrace.App.Services;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Analytics;
using CPTrace.Core.Formatting;
using CPTrace.Core.Models;

namespace CPTrace.App.ViewModels;

public sealed record AlertConditionOption(AlertCondition Condition, string Label, string ThresholdHint, bool IsPercent);

/// <summary>One rule in the Alerts list, with its live "now" value.</summary>
public sealed partial class AlertRuleRowViewModel : ObservableObject
{
    private readonly IAlertStore _store;

    public AlertRuleRowViewModel(AlertRule rule, IAlertStore store)
    {
        Rule = rule;
        _store = store;
        _isEnabled = rule.IsEnabled;
    }

    public AlertRule Rule { get; }

    public string Name => Rule.Name;

    public string KindLabel => Rule.Kind == WatchKind.Chain ? "CHAIN" : "PROTOCOL";

    public string Description => AlertEvaluator.DescribeRule(Rule);

    public bool IsTriggered => Rule.IsEnabled && Rule.IsTriggered;

    public string StatusText => !Rule.IsEnabled
        ? "Paused"
        : Rule.IsTriggered
            ? $"Triggered {Rule.LastTriggeredAt:MMM d, HH:mm}"
            : Rule.LastTriggeredAt is { } last ? $"Watching · last fired {last:MMM d, HH:mm}" : "Watching";

    [ObservableProperty]
    private string _currentText = "Waiting for data…";

    [ObservableProperty]
    private bool _isEnabled;

    partial void OnIsEnabledChanged(bool value)
    {
        if (Rule.IsEnabled == value)
        {
            return;
        }

        Rule.IsEnabled = value;
        Rule.IsTriggered = false; // re-arm on resume so a standing condition notifies again
        _ = _store.SaveAlertRulesAsync();
    }

    public void Refresh(AlertSnapshot? snapshot)
    {
        CurrentText = snapshot switch
        {
            null => "Not in the latest data",
            { } s when Rule.Condition is AlertCondition.RisesByPct24h or AlertCondition.DropsByPct24h =>
                $"Now {ChangeFormatter.FormatPercent(s.Change1dPct)} (24h)",
            { } s => $"Now {CompactNumberFormatter.FormatUsd(s.TvlUsd)}",
        };
        OnPropertyChanged(nameof(IsTriggered));
        OnPropertyChanged(nameof(StatusText));
    }
}

public sealed partial class AlertsViewModel : ObservableObject
{
    private const int SearchResultCount = 6;

    private static readonly AlertConditionOption[] AllConditions =
    {
        new(AlertCondition.TvlBelow, "TVL falls to or below", "e.g. 500M or 1.2B", false),
        new(AlertCondition.TvlAbove, "TVL rises to or above", "e.g. 500M or 1.2B", false),
        new(AlertCondition.DropsByPct24h, "TVL drops in 24h by at least", "percent, e.g. 10", true),
        new(AlertCondition.RisesByPct24h, "TVL rises in 24h by at least", "percent, e.g. 10", true),
    };

    private readonly IAlertStore _store;
    private readonly AlertService _alerts;
    private readonly Dispatcher _dispatcher;
    private IReadOnlyList<Chain> _chains = Array.Empty<Chain>();
    private IReadOnlyList<Protocol> _protocols = Array.Empty<Protocol>();

    public ObservableCollection<AlertRuleRowViewModel> Rules { get; } = new();

    public ObservableCollection<CompareCandidate> SearchResults { get; } = new();

    public ObservableCollection<AlertConditionOption> Conditions { get; } = new();

    public ObservableCollection<AlertFired> History => _alerts.History;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTarget))]
    private CompareCandidate? _selectedTarget;

    public bool HasTarget => SelectedTarget is not null;

    [ObservableProperty]
    private AlertConditionOption? _selectedCondition;

    [ObservableProperty]
    private string _thresholdText = string.Empty;

    [ObservableProperty]
    private string? _formError;

    [ObservableProperty]
    private int _activeCount;

    [ObservableProperty]
    private int _triggeredCount;

    public AlertsViewModel(IMarketDataFeed feed, IAlertStore store, AlertService alerts)
    {
        _store = store;
        _alerts = alerts;
        _dispatcher = System.Windows.Application.Current!.Dispatcher;

        feed.ChainsUpdated += (_, chains) => _dispatcher.BeginInvoke(() => { _chains = chains; RefreshSearchResults(); });
        feed.ProtocolsUpdated += (_, protocols) => _dispatcher.BeginInvoke(() => { _protocols = protocols; RefreshSearchResults(); });
        store.AlertRulesChanged += (_, _) => _dispatcher.BeginInvoke(RebuildRules);
        alerts.SnapshotsUpdated += (_, _) => RefreshRowValues();

        RebuildConditions();
        RebuildRules();
    }

    partial void OnSearchTextChanged(string value) => RefreshSearchResults();

    partial void OnSelectedTargetChanged(CompareCandidate? value) => RebuildConditions();

    partial void OnSelectedConditionChanged(AlertConditionOption? value) => FormError = null;

    private void RefreshSearchResults()
    {
        SearchResults.Clear();
        var query = SearchText.Trim();
        if (query.Length == 0)
        {
            return;
        }

        var matches = _chains.Where(c => c.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Select(c => new CompareCandidate(WatchKind.Chain, c.Slug, c.Name, c.TvlUsd, null))
            .Concat(_protocols.Where(p => p.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                .Select(p => new CompareCandidate(WatchKind.Protocol, p.Slug, p.Name, p.TvlUsd, p.LogoUrl)))
            .OrderByDescending(c => c.TvlUsd)
            .Take(SearchResultCount);

        foreach (var candidate in matches)
        {
            SearchResults.Add(candidate);
        }
    }

    private void RebuildConditions()
    {
        var previous = SelectedCondition?.Condition;
        Conditions.Clear();
        foreach (var option in AllConditions.Where(o => AlertEvaluator.SupportsCondition(SelectedTarget?.Kind ?? WatchKind.Protocol, o.Condition)))
        {
            Conditions.Add(option);
        }

        SelectedCondition = Conditions.FirstOrDefault(c => c.Condition == previous) ?? Conditions.FirstOrDefault();
    }

    private void RebuildRules()
    {
        Rules.Clear();
        foreach (var rule in _store.GetAlertRules())
        {
            Rules.Add(new AlertRuleRowViewModel(rule, _store));
        }

        RefreshRowValues();
    }

    private void RefreshRowValues()
    {
        foreach (var row in Rules)
        {
            row.Refresh(_alerts.GetSnapshot(row.Rule.Kind, row.Rule.Key));
        }

        ActiveCount = Rules.Count(r => r.Rule.IsEnabled);
        TriggeredCount = Rules.Count(r => r.IsTriggered);
    }

    [RelayCommand]
    private void SelectTarget(CompareCandidate? candidate)
    {
        if (candidate is null)
        {
            return;
        }

        SelectedTarget = candidate;
        SearchText = string.Empty;
        FormError = null;
    }

    [RelayCommand]
    private void ClearTarget() => SelectedTarget = null;

    [RelayCommand]
    private async Task AddRuleAsync()
    {
        if (SelectedTarget is not { } target)
        {
            FormError = "Pick a chain or protocol first.";
            return;
        }

        if (SelectedCondition is not { } condition)
        {
            FormError = "Pick a condition.";
            return;
        }

        if (!CompactNumberParser.TryParse(ThresholdText, out var threshold) || threshold <= 0)
        {
            FormError = condition.IsPercent ? "Enter a positive percentage, e.g. 10." : "Enter an amount, e.g. 500M or 1.2B.";
            return;
        }

        if (condition.IsPercent && threshold >= 100 && condition.Condition == AlertCondition.DropsByPct24h)
        {
            FormError = "A 24h drop can't exceed 100%.";
            return;
        }

        await _store.AddAlertRuleAsync(new AlertRule
        {
            Kind = target.Kind,
            Key = target.Key,
            Name = target.Name,
            Condition = condition.Condition,
            Threshold = threshold,
        });

        ThresholdText = string.Empty;
        FormError = null;
    }

    [RelayCommand]
    private Task RemoveRuleAsync(AlertRuleRowViewModel? row) =>
        row is null ? Task.CompletedTask : _store.RemoveAlertRuleAsync(row.Rule.Id);

    [RelayCommand]
    private void ClearHistory() => _alerts.ClearHistory();
}
