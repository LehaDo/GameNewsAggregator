using GameNewsAggregator.Configuration;
using GameNewsAggregator.Services;
using Microsoft.Extensions.Options;

namespace GameNewsAggregator.Background;

/// <summary>
/// Ежедневный сбор по играм из белого списка.
/// </summary>
public class DailyCollectionService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptionsMonitor<GamesOptions> _gamesOptions;
    private readonly ILogger<DailyCollectionService> _logger;

    public DailyCollectionService(
        IServiceScopeFactory scopeFactory,
        IOptionsMonitor<GamesOptions> gamesOptions,
        ILogger<DailyCollectionService> logger)
    {
        _scopeFactory = scopeFactory;
        _gamesOptions = gamesOptions;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;
            var nextRun = now.Date.AddDays(now.Hour >= 6 ? 1 : 0).AddHours(6);
            var delay = nextRun - now;
            if (delay < TimeSpan.Zero)
                delay = TimeSpan.Zero;

            _logger.LogInformation("Next collection scheduled at {NextRun}", nextRun);
            await Task.Delay(delay, stoppingToken);

            await RunAsync(stoppingToken);
        }
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        var games = _gamesOptions.CurrentValue.Games
            .Select(g => g.Name)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        _logger.LogInformation("Daily collection started for {Count} games", games.Count);

        using var scope = _scopeFactory.CreateScope();
        var pipeline = scope.ServiceProvider.GetRequiredService<ICollectAndSummarizeService>();
        var gameLock = scope.ServiceProvider.GetRequiredService<GameLockService>();

        foreach (var game in games)
        {
            try
            {
                using (await gameLock.AcquireAsync(game, cancellationToken))
                {
                    await pipeline.RunAsync(game, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Daily collection failed for {Game}", game);
            }
        }

        _logger.LogInformation("Daily collection finished");
    }
}
