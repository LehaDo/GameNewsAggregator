namespace GameNewsAggregator.Features.Content;

/// <summary>
/// Запрос сырых материалов по игре (для отладки).
/// </summary>
public record GetContentQuery(string GameName) : MediatR.IRequest<IReadOnlyList<Models.ContentItem>>;
