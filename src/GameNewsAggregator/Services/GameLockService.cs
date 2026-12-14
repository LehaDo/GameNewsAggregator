using System.Collections.Concurrent;

namespace GameNewsAggregator.Services;

/// <summary>
/// In-memory lock по имени игры: один сбор/выжимка одновременно.
/// </summary>
public class GameLockService
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Захватывает lock по игре. Освобождать через Dispose.
    /// </summary>
    public async Task<IDisposable> AcquireAsync(string gameName, CancellationToken cancellationToken = default)
    {
        var key = gameName.Trim();
        var semaphore = _locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(cancellationToken);
        return new Releaser(semaphore);
    }

    private sealed class Releaser(SemaphoreSlim semaphore) : IDisposable
    {
        public void Dispose() => semaphore.Release();
    }
}
