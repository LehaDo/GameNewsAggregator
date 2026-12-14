namespace GameNewsAggregator.Storage;

/// <summary>
/// Кэшированная выжимка. Каждая генерация — отдельная запись, история не затирается.
/// </summary>
public class CachedSummary {
    /// <summary>Идентификатор записи.</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Название игры.</summary>
    public string GameName { get; set; } = string.Empty;

    /// <summary>Сериализованная выжимка (JSON).</summary>
    public string Json { get; set; } = string.Empty;

    /// <summary>Дата генерации выжимки (UTC).</summary>
    public DateTime GeneratedAt { get; set; }
}
