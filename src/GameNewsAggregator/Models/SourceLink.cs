namespace GameNewsAggregator.Models;

/// <summary>
/// Ссылка на источник.
/// </summary>
public class SourceLink
{
    /// <summary>Источник: YouTube, Reddit, X, RssBlogs.</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>URL.</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>Краткое описание ссылки (заголовок поста/комментария).</summary>
    public string? Label { get; set; }
}
