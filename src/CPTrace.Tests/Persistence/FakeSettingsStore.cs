using CPTrace.Core.Abstractions;
using CPTrace.Core.Models;

namespace CPTrace.Tests.Persistence;

public sealed class FakeSettingsStore : ISettingsStore
{
    private readonly AppSettings _initial;

    public FakeSettingsStore(AppSettings initial)
    {
        _initial = initial;
    }

    public AppSettings? Saved { get; private set; }

    public AppSettings Load() => _initial;

    public Task SaveAsync(AppSettings settings, CancellationToken ct = default)
    {
        Saved = settings;
        return Task.CompletedTask;
    }
}
