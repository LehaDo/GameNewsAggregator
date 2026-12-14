namespace GameNewsAggregator.Sources;

using GameNewsAggregator.Models;

/// <summary>
/// Адаптер источника данных. Каждый источник (YouTube, Reddit, RSS и т.д.) реализует этот интерфейс.
/// </summary>
public interface ISourceAdapter
{
    /// <summary>Уникальное имя источника.</summary>
    string Name { get; }

    /// <summary>Включён ли адаптер в текущей конфигурации.</summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Собирает материалы по игре.
    /// </summary>
    /// <param name="gameName">Каноническое название игры.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Список найденных материалов.</returns>
    Task<IReadOnlyList<ContentItem>> CollectAsync(string gameName, CancellationToken cancellationToken = default);
}
