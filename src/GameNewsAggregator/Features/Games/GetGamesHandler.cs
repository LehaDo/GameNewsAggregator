using GameNewsAggregator.Configuration;
using MediatR;
using Microsoft.Extensions.Options;

namespace GameNewsAggregator.Features.Games;

/// <summary>
/// Обработчик запроса списка игр.
/// </summary>
public class GetGamesHandler : IRequestHandler<GetGamesQuery, IReadOnlyList<GameListItem>>
{
    private readonly IOptionsMonitor<GamesOptions> _gamesOptions;

    public GetGamesHandler(IOptionsMonitor<GamesOptions> gamesOptions)
    {
        _gamesOptions = gamesOptions;
    }

    public Task<IReadOnlyList<GameListItem>> Handle(GetGamesQuery request, CancellationToken cancellationToken)
    {
        var games = _gamesOptions.CurrentValue.Games
            .Select(g => new GameListItem(g.Name, g.Variants.Count))
            .ToList();
        return Task.FromResult<IReadOnlyList<GameListItem>>(games);
    }
}
