namespace GameNewsAggregator.Services;

using GameNewsAggregator.Models;

/// <summary>
/// Оркестратор сбора контента со всех включённых источников.
/// </summary>
public interface IContentCollector
{
    /// <summary>
    /// Собирает материалы по игре со всех активных адаптеров и выполняет дедупликацию.
    /// </summary>
    Task<IReadOnlyList<ContentItem>> CollectAsync(string gameName, CancellationToken cancellationToken = default);
}
