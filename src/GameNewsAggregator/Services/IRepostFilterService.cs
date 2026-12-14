namespace GameNewsAggregator.Services;

using GameNewsAggregator.Models;

/// <summary>
/// Фильтр чистых репостов официального контента.
/// Материалы от официальных источников сохраняются всегда.
/// Репосты без добавления нового контента отсекаются.
/// </summary>
public interface IRepostFilterService
{
    IReadOnlyList<ContentItem> FilterReposts(IEnumerable<ContentItem> items, GameSearchConfig? gameConfig);
}
