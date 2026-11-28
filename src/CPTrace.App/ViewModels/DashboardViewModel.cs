using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Models;

namespace CPTrace.App.ViewModels;

public sealed partial class DashboardViewModel : ObservableObject
{
    private readonly Dictionary<string, ChainRowViewModel> _bySlug = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dispatcher _dispatcher;

    public ObservableCollection<ChainRowViewModel> Chains { get; } = new();

    [ObservableProperty]
    private bool _isLoading = true;

    public DashboardViewModel(IMarketDataFeed marketDataFeed, IRpcHealthFeed rpcHealthFeed)
    {
        _dispatcher = System.Windows.Application.Current!.Dispatcher;
        marketDataFeed.ChainsUpdated += OnChainsUpdated;
        rpcHealthFeed.HealthUpdated += OnHealthUpdated;
    }

    private void OnChainsUpdated(object? sender, IReadOnlyList<Chain> chains)
    {
        _dispatcher.BeginInvoke(() =>
        {
            foreach (var chain in chains)
            {
                if (_bySlug.TryGetValue(chain.Slug, out var row))
                {
                    row.UpdateTvl(chain);
                }
                else
                {
                    row = new ChainRowViewModel(chain);
                    _bySlug[chain.Slug] = row;
                    Chains.Add(row);
                }
            }

            var sorted = Chains.OrderByDescending(c => c.TvlUsd).ToList();
            for (var i = 0; i < sorted.Count; i++)
            {
                var currentIndex = Chains.IndexOf(sorted[i]);
                if (currentIndex != i)
                {
                    Chains.Move(currentIndex, i);
                }
            }

            IsLoading = false;
        });
    }

    private void OnHealthUpdated(object? sender, ChainHealth health)
    {
        _dispatcher.BeginInvoke(() =>
        {
            if (_bySlug.TryGetValue(health.ChainSlug, out var row))
            {
                row.UpdateHealth(health);
            }
        });
    }
}
