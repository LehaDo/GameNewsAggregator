namespace GameNewsAggregator.Services;

using GameNewsAggregator.Configuration;
using GameNewsAggregator.Models;
using GameNewsAggregator.Sources;
using Microsoft.Extensions.Options;

/// <summary>
/// Оркестратор, который вызывает все включённые адаптеры источников и выполняет дедупликацию.
/// </summary>
public class ContentCollector : IContentCollector
{
    private readonly IEnumerable<ISourceAdapter> _adapters;
    private readonly IDeduplicationService _deduplication;
    private readonly IRepostFilterService _repostFilter;
    private readonly IOptionsMonitor<GamesOptions> _gamesOptions;
    private readonly ILogger<ContentCollector> _logger;

    /// <summary>
    /// Создаёт оркестратор сбора.
    /// </summary>
    public ContentCollector(
        IEnumerable<ISourceAdapter> adapters,
        IDeduplicationService deduplication,
        IRepostFilterService repostFilter,
        IOptionsMonitor<GamesOptions> gamesOptions,
        ILogger<ContentCollector> logger)
    {
        _adapters = adapters;
        _deduplication = deduplication;
        _repostFilter = repostFilter;
        _gamesOptions = gamesOptions;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ContentItem>> CollectAsync(string gameName, CancellationToken cancellationToken = default)
    {
        var allItems = new List<ContentItem>();

        foreach (var adapter in _adapters.Where(a => a.IsEnabled))
        {
            try
            {
                var items = await adapter.CollectAsync(gameName, cancellationToken);
                allItems.AddRange(items);
                _logger.LogInformation("Adapter {Adapter} returned {Count} items", adapter.Name, items.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error collecting from {Adapter}", adapter.Name);
            }
        }

        var deduplicated = _deduplication.Deduplicate(allItems);

        var gameConfig = _gamesOptions.CurrentValue.Games
            .FirstOrDefault(g => string.Equals(g.Name, gameName, StringComparison.OrdinalIgnoreCase));

        return _repostFilter.FilterReposts(deduplicated, gameConfig);
    }
}
