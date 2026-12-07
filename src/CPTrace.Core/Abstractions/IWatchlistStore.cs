using CPTrace.Core.Models;

namespace CPTrace.Core.Abstractions;

public interface IWatchlistStore
{
    event EventHandler? WatchlistChanged;

    IReadOnlyList<WatchItem> GetWatchlist();

    bool IsWatched(WatchKind kind, string key);

    /// <summary>Stars the item if it isn't watched, unstars it if it is; saves immediately.</summary>
    /// <returns>Whether the item is watched after the toggle.</returns>
    Task<bool> ToggleAsync(WatchKind kind, string key, string name, CancellationToken ct = default);
}
