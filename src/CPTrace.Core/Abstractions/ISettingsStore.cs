using CPTrace.Core.Models;

namespace CPTrace.Core.Abstractions;

public interface ISettingsStore
{
    AppSettings Load();

    Task SaveAsync(AppSettings settings, CancellationToken ct = default);
}
