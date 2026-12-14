namespace GameNewsAggregator.Models;

/// <summary>
/// Карточка одной темы/обсуждения.
/// </summary>
public class TopicCard
{
    /// <summary>Заголовок темы.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Тип: Article, Video, Discussion, BugReport, Opinion.
    /// </summary>
    public string Type { get; set; } = "Discussion";

    /// <summary>
    /// Краткий пересказ на русском.
    /// Для статей/роликов — главное.
    /// Для обсуждений — о чём спорят, аргументы сторон, что нового.
    /// </summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>Подтверждённые факты (если есть).</summary>
    public List<string> ConfirmedFacts { get; set; } = new();

    /// <summary>Мнения и сообщения об ошибках (отдельно от фактов).</summary>
    public List<string> OpinionsAndBugs { get; set; } = new();

    /// <summary>
    /// Ссылки на источники (ветки, ключевые сообщения, статьи, ролики).
    /// </summary>
    public List<SourceLink> Links { get; set; } = new();

    /// <summary>true, если доступен только заголовок (нет текста/описания).</summary>
    public bool TitleOnly { get; set; }

    /// <summary>Дата публикации материала (если известна).</summary>
    public DateTime? PublishedAt { get; set; }

    /// <summary>Краткая выжимка комментариев к материалу (для видео/постов).</summary>
    public string? CommentsSummary { get; set; }
}
