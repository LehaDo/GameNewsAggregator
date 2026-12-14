namespace GameNewsAggregator.Models;

/// <summary>
/// Представляет один собранный материал (новость, статью, видео, пост и т.д.).
/// </summary>
public class ContentItem {
    /// <summary>Внутренний уникальный идентификатор.</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Источник материала (YouTube, Reddit, RssBlogs и т.д.).</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>Идентификатор материала во внешней системе.</summary>
    public string ExternalId { get; set; } = string.Empty;

    /// <summary>Прямая ссылка на материал.</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>Заголовок.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Краткий фрагмент содержимого.</summary>
    public string? ContentSnippet { get; set; }

    /// <summary>Перевод фрагмента на русский. Заголовок не переводится.</summary>
    public string? TranslatedSnippet { get; set; }

    /// <summary>Автор (если известен).</summary>
    public string? Author { get; set; }

    /// <summary>Дата публикации (UTC).</summary>
    public DateTime? PublishedAt { get; set; }

    /// <summary>Нормализованное название игры, к которой относится материал.</summary>
    public string GameName { get; set; } = string.Empty;

    /// <summary>Время сбора материала (UTC).</summary>
    public DateTime CollectedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Хеш для дедупликации.</summary>
    public string ContentHash { get; set; } = string.Empty;

    /// <summary>Является ли элемент комментарием/ответом (а не основным постом/видео).</summary>
    public bool IsComment { get; set; }

    /// <summary>Идентификатор родительского поста/видео (если это комментарий).</summary>
    public string? ParentExternalId { get; set; }

    /// <summary>Ссылка на тред/видео, к которому относится комментарий.</summary>
    public string? ThreadUrl { get; set; }
}
