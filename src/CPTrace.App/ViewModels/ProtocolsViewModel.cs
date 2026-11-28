using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Models;

namespace CPTrace.App.ViewModels;

public sealed partial class ProtocolsViewModel : ObservableObject
{
    private readonly Dispatcher _dispatcher;
    private List<Protocol> _all = new();

    public ObservableCollection<Protocol> Protocols { get; } = new();

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _isLoading = true;

    public ProtocolsViewModel(IMarketDataFeed marketDataFeed)
    {
        _dispatcher = System.Windows.Application.Current!.Dispatcher;
        marketDataFeed.ProtocolsUpdated += OnProtocolsUpdated;
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    private void OnProtocolsUpdated(object? sender, IReadOnlyList<Protocol> protocols)
    {
        _dispatcher.BeginInvoke(() =>
        {
            _all = protocols.ToList();
            IsLoading = false;
            ApplyFilter();
        });
    }

    private void ApplyFilter()
    {
        IEnumerable<Protocol> filtered = _all;

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            filtered = filtered.Where(p =>
                p.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                (p.Category?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var ordered = filtered.OrderByDescending(p => p.TvlUsd).ToList();

        Protocols.Clear();
        foreach (var protocol in ordered)
        {
            Protocols.Add(protocol);
        }
    }
}
