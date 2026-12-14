namespace GameNewsAggregator.Features.Games;

/// <summary>
/// Запрос белого списка игр.
/// </summary>
public record GetGamesQuery : MediatR.IRequest<IReadOnlyList<GameListItem>>;

/// <summary>
/// Элемент списка игр.
/// </summary>
public record GameListItem(string Name, int VariantsCount);
