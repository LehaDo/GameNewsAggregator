namespace GameNewsAggregator.Models;

/// <summary>
/// Конфигурация поиска для конкретной игры: основное название и варианты.
/// </summary>
public class GameSearchConfig
{
    /// <summary>Основное (каноническое) название игры.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Варианты написания, аббревиатуры, транслит и т.д.
    /// Пример: ["BG3", "Baldur's Gate 3", "Балдурс Гейт 3"]
    /// </summary>
    public List<string> Variants { get; set; } = new();

    /// <summary>
    /// Дополнительные ключевые слова/механики, которые помогают отсечь одноимённые игры.
    /// Пример: ["skill tree", "endgame", "crafting"]
    /// </summary>
    public List<string> Keywords { get; set; } = new();

    /// <summary>
    /// Официальные источники/каналы игры.
    /// Используются только как эталон для отсечения чистых репостов.
    /// В итоговый результат материалы от официальных источников не попадают —
    /// выдаётся только уникальный контент от сторонних авторов.
    /// </summary>
    public List<OfficialSource> OfficialSources { get; set; } = new();
}
