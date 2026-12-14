namespace GameNewsAggregator.Features.Collection;

/// <summary>
/// Команда принудительного сбора и генерации выжимки.
/// </summary>
public record CollectGameCommand(string GameName) : MediatR.IRequest<CollectGameResult>;

/// <summary>
/// Результат сбора.
/// </summary>
public record CollectGameResult(string GameName, int Collected, bool SummaryGenerated, DateTime CollectedAt);
