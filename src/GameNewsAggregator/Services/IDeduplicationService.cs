namespace GameNewsAggregator.Services;

using GameNewsAggregator.Models;

public interface IDeduplicationService
{
    IReadOnlyList<ContentItem> Deduplicate(IEnumerable<ContentItem> items);
}
