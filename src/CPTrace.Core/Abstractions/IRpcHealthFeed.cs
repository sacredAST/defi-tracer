using CPTrace.Core.Models;

namespace CPTrace.Core.Abstractions;

public interface IRpcHealthFeed
{
    event EventHandler<ChainHealth>? HealthUpdated;
}
