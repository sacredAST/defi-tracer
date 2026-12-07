using CommunityToolkit.Mvvm.ComponentModel;
using CPTrace.Core.Models;

namespace CPTrace.App.ViewModels;

/// <summary>
/// One row of the Protocols table. Wraps the immutable <see cref="Core.Models.Protocol"/> so the row
/// can carry UI state (the watchlist star); property names match the model's so the column
/// sorter's Tag names keep working.
/// </summary>
public sealed partial class ProtocolRowViewModel : ObservableObject
{
    public ProtocolRowViewModel(Protocol protocol)
    {
        Protocol = protocol;
    }

    public Protocol Protocol { get; }

    public string Slug => Protocol.Slug;

    public string Name => Protocol.Name;

    public string? Category => Protocol.Category;

    public double TvlUsd => Protocol.TvlUsd;

    public double? Change1dPct => Protocol.Change1dPct;

    public double? Change7dPct => Protocol.Change7dPct;

    public IReadOnlyList<string> Chains => Protocol.Chains;

    public string? LogoUrl => Protocol.LogoUrl;

    [ObservableProperty]
    private bool _isWatched;
}
