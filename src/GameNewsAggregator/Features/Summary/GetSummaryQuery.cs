namespace GameNewsAggregator.Features.Summary;

/// <summary>
/// Запрос выжимки по игре.
/// </summary>
public record GetSummaryQuery(string GameName, bool Force) : MediatR.IRequest<GetSummaryResult>;

/// <summary>
/// Результат запроса выжимки.
/// </summary>
public record GetSummaryResult(bool FromCache, Models.GameSummary? Summary);
