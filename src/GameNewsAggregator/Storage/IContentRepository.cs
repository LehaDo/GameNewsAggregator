namespace GameNewsAggregator.Storage;

using GameNewsAggregator.Models;

public interface IContentRepository {
    /// <summary>
    /// Сохраняет материалы. Существующие с тем же хешем не трогает, старые не удаляет.
    /// </summary>
    Task SaveAsync(string gameName, IEnumerable<ContentItem> items, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает материалы по игре.
    /// </summary>
    Task<IReadOnlyList<ContentItem>> GetByGameAsync(string gameName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает дату последнего сбора для игры (UTC), или null если данных нет.
    /// </summary>
    Task<DateTime?> GetLastCollectedAtAsync(string gameName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверяет, есть ли свежие данные за сегодня (UTC).
    /// </summary>
    Task<bool> HasFreshDataAsync(string gameName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохраняет выжимку.
    /// </summary>
    Task SaveSummaryAsync(string gameName, GameSummary summary, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает кэшированную выжимку или null.
    /// </summary>
    Task<GameSummary?> GetSummaryAsync(string gameName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверяет, есть ли свежая выжимка за сегодня.
    /// </summary>
    Task<bool> HasFreshSummaryAsync(string gameName, CancellationToken cancellationToken = default);
}
