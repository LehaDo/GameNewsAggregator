namespace GameNewsAggregator.Models;

/// <summary>
/// Краткая выжимка по игре для фронтенда.
/// </summary>
public class GameSummary
{
    /// <summary>Название игры.</summary>
    public string GameName { get; set; } = string.Empty;

    /// <summary>Дата генерации выжимки (UTC).</summary>
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Карточки тем. Каждая карточка объединяет обсуждения одной темы с разных площадок.
    /// </summary>
    public List<TopicCard> Topics { get; set; } = new();

    /// <summary>Общий краткий обзор (если есть).</summary>
    public string? OverallSummary { get; set; }
}
