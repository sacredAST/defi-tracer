using CPTrace.Core.Models;

namespace CPTrace.Core.Abstractions;

public interface IProxyConfigProvider
{
    ProxySettings Current { get; }
}
