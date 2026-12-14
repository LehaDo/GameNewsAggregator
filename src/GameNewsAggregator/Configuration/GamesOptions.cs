namespace GameNewsAggregator.Configuration;

using GameNewsAggregator.Models;

/// <summary>
/// Конфигурация игр для поиска.
/// Здесь задаются названия игр и их варианты написания.
/// </summary>
public class GamesOptions
{
    /// <summary>Список игр с вариантами названий.</summary>
    public List<GameSearchConfig> Games { get; set; } = new();
}
