namespace GameNewsAggregator.Storage;

/// <summary>
/// Метаданные последнего сбора по игре.
/// </summary>
public class CollectionMetadata
{
    /// <summary>Название игры (ключ).</summary>
    public string GameName { get; set; } = string.Empty;

    /// <summary>Дата последнего сбора (UTC).</summary>
    public DateTime LastCollectedAt { get; set; }
}
