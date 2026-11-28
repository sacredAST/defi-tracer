using CommunityToolkit.Mvvm.ComponentModel;
using CPTrace.Core.Models;

namespace CPTrace.App.ViewModels;

public sealed partial class RpcEndpointRowViewModel : ObservableObject
{
    public string ChainSlug { get; }
    public string Name { get; }
    public string Url { get; }
    public bool IsDefault { get; }

    [ObservableProperty]
    private string? _testStatus;

    public RpcEndpointRowViewModel(RpcEndpoint endpoint)
    {
        ChainSlug = endpoint.ChainSlug;
        Name = endpoint.Name;
        Url = endpoint.Url;
        IsDefault = endpoint.IsDefault;
    }
}
