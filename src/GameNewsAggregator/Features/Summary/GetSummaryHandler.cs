using GameNewsAggregator.Configuration;
using GameNewsAggregator.Services;
using GameNewsAggregator.Storage;
using MediatR;
using Microsoft.Extensions.Options;

namespace GameNewsAggregator.Features.Summary;

/// <summary>
/// Обработчик запроса выжимки.
/// При force или отсутствии свежей выжимки выполняет полный цикл сбора.
/// </summary>
public class GetSummaryHandler : IRequestHandler<GetSummaryQuery, GetSummaryResult>
{
    private readonly ICollectAndSummarizeService _pipeline;
    private readonly IContentRepository _repository;
    private readonly IOptionsMonitor<GamesOptions> _gamesOptions;
    private readonly GameLockService _lock;

    public GetSummaryHandler(
        ICollectAndSummarizeService pipeline,
        IContentRepository repository,
        IOptionsMonitor<GamesOptions> gamesOptions,
        GameLockService gameLock)
    {
        _pipeline = pipeline;
        _repository = repository;
        _gamesOptions = gamesOptions;
        _lock = gameLock;
    }

    public async Task<GetSummaryResult> Handle(GetSummaryQuery request, CancellationToken cancellationToken)
    {
        if (!IsGameAllowed(request.GameName))
            throw new InvalidOperationException($"Игра '{request.GameName}' не в белом списке.");

        if (!request.Force && await _repository.HasFreshSummaryAsync(request.GameName, cancellationToken))
        {
            var cached = await _repository.GetSummaryAsync(request.GameName, cancellationToken);
            return new GetSummaryResult(true, cached);
        }

        using (await _lock.AcquireAsync(request.GameName, cancellationToken))
        {
            if (!request.Force && await _repository.HasFreshSummaryAsync(request.GameName, cancellationToken))
            {
                var cached = await _repository.GetSummaryAsync(request.GameName, cancellationToken);
                return new GetSummaryResult(true, cached);
            }

            var (_, summary) = await _pipeline.RunAsync(request.GameName, cancellationToken);
            return new GetSummaryResult(false, summary);
        }
    }

    private bool IsGameAllowed(string gameName) =>
        _gamesOptions.CurrentValue.Games.Any(g =>
            string.Equals(g.Name, gameName, StringComparison.OrdinalIgnoreCase));
}
