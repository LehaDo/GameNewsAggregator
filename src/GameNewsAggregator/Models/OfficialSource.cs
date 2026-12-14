namespace GameNewsAggregator.Models;

/// <summary>
/// Описание официального канала/автора.
/// Используется как эталон для отсечения чистых репостов.
/// </summary>
public class OfficialSource
{
    /// <summary>Тип источника: YouTube, Reddit, Domain и т.д.</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Идентификатор: channel ID / username / домен.
    /// Примеры: "UCxxxx" (YouTube), "MulticastGames" (Reddit), "multicastgames.com" (домен)
    /// </summary>
    public string Identifier { get; set; } = string.Empty;

    /// <summary>Человекочитаемое название (опционально).</summary>
    public string? DisplayName { get; set; }
}
