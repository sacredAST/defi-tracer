using System.Collections.ObjectModel;
using System.Windows.Threading;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Analytics;
using CPTrace.Core.Models;

namespace CPTrace.App.Services;

/// <summary>
/// Evaluates alert rules every time fresh chain/protocol data arrives, persists their triggered
/// state, keeps this session's fired alerts, and raises <see cref="AlertFired"/> for the tray
/// notification. Constructed at startup (App.xaml.cs) so alerts run even if the Alerts page is
/// never opened.
/// </summary>
public sealed class AlertService
{
    private const int HistoryLimit = 100;

    private readonly IAlertStore _store;
    private readonly Dispatcher _dispatcher;

    /// <summary>Latest known values per target, so the Alerts page can show "now" next to each rule.</summary>
    private readonly Dictionary<string, AlertSnapshot> _chainSnapshots = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, AlertSnapshot> _protocolSnapshots = new(StringComparer.OrdinalIgnoreCase);

    public ObservableCollection<AlertFired> History { get; } = new();

    public event EventHandler<AlertFired>? AlertFired;

    /// <summary>Raised after snapshots refresh (rules may show new current values).</summary>
    public event EventHandler? SnapshotsUpdated;

    public AlertService(IMarketDataFeed feed, IAlertStore store)
    {
        _store = store;
        _dispatcher = System.Windows.Application.Current!.Dispatcher;

        feed.ChainsUpdated += (_, chains) => _dispatcher.BeginInvoke(() =>
        {
            Replace(_chainSnapshots, chains.Select(c => (c.Slug, new AlertSnapshot(c.TvlUsd, null))));
            Evaluate(WatchKind.Chain, _chainSnapshots);
        });
        feed.ProtocolsUpdated += (_, protocols) => _dispatcher.BeginInvoke(() =>
        {
            Replace(_protocolSnapshots, protocols.Select(p => (p.Slug, new AlertSnapshot(p.TvlUsd, p.Change1dPct))));
            Evaluate(WatchKind.Protocol, _protocolSnapshots);
        });

        // A newly added rule is checked right away against the data we already have.
        store.AlertRulesChanged += (_, _) => _dispatcher.BeginInvoke(() =>
        {
            Evaluate(WatchKind.Chain, _chainSnapshots);
            Evaluate(WatchKind.Protocol, _protocolSnapshots);
        });
    }

    public AlertSnapshot? GetSnapshot(WatchKind kind, string key) =>
        (kind == WatchKind.Chain ? _chainSnapshots : _protocolSnapshots).TryGetValue(key, out var s) ? s : null;

    public void ClearHistory() => History.Clear();

    private static void Replace(Dictionary<string, AlertSnapshot> target, IEnumerable<(string Key, AlertSnapshot Snapshot)> items)
    {
        target.Clear();
        foreach (var (key, snapshot) in items)
        {
            target.TryAdd(key, snapshot);
        }
    }

    private void Evaluate(WatchKind kind, IReadOnlyDictionary<string, AlertSnapshot> snapshots)
    {
        SnapshotsUpdated?.Invoke(this, EventArgs.Empty);
        if (snapshots.Count == 0)
        {
            return;
        }

        var rules = _store.GetAlertRules();
        var before = rules.Select(r => r.IsTriggered).ToList();
        var fired = AlertEvaluator.Evaluate(rules, kind, snapshots, DateTimeOffset.Now);

        foreach (var alert in fired)
        {
            History.Insert(0, alert);
            AlertFired?.Invoke(this, alert);
        }

        while (History.Count > HistoryLimit)
        {
            History.RemoveAt(History.Count - 1);
        }

        // Persist only when some rule's triggered state actually flipped.
        if (rules.Select(r => r.IsTriggered).Where((t, i) => t != before[i]).Any())
        {
            _ = _store.SaveAlertRulesAsync();
        }
    }
}
