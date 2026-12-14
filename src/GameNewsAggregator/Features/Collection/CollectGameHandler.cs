using GameNewsAggregator.Configuration;
using GameNewsAggregator.Services;
using MediatR;
using Microsoft.Extensions.Options;

namespace GameNewsAggregator.Features.Collection;

/// <summary>
/// Обработчик команды сбора.
/// </summary>
public class CollectGameHandler : IRequestHandler<CollectGameCommand, CollectGameResult>
{
    private readonly ICollectAndSummarizeService _pipeline;
    private readonly IOptionsMonitor<GamesOptions> _gamesOptions;
    private readonly GameLockService _lock;

    public CollectGameHandler(
        ICollectAndSummarizeService pipeline,
        IOptionsMonitor<GamesOptions> gamesOptions,
        GameLockService gameLock)
    {
        _pipeline = pipeline;
        _gamesOptions = gamesOptions;
        _lock = gameLock;
    }

    public async Task<CollectGameResult> Handle(CollectGameCommand request, CancellationToken cancellationToken)
    {
        if (!IsGameAllowed(request.GameName))
            throw new InvalidOperationException($"Игра '{request.GameName}' не в белом списке.");

        using (await _lock.AcquireAsync(request.GameName, cancellationToken))
        {
            var (items, _) = await _pipeline.RunAsync(request.GameName, cancellationToken);
            return new CollectGameResult(request.GameName, items.Count, true, DateTime.UtcNow);
        }
    }

    private bool IsGameAllowed(string gameName) =>
        _gamesOptions.CurrentValue.Games.Any(g =>
            string.Equals(g.Name, gameName, StringComparison.OrdinalIgnoreCase));
}
