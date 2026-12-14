using GameNewsAggregator.Models;
using GameNewsAggregator.Storage;

namespace GameNewsAggregator.Services;

/// <summary>
/// Полный цикл: сбор материалов, сохранение и генерация выжимки.
/// </summary>
public interface ICollectAndSummarizeService {
    /// <summary>
    /// Собирает материалы и строит выжимку. Вызывающий должен держать lock по игре.
    /// </summary>
    Task<(IReadOnlyList<ContentItem> Items, GameSummary Summary)> RunAsync(
        string gameName, CancellationToken cancellationToken = default);
}

public class CollectAndSummarizeService : ICollectAndSummarizeService {
    private readonly IContentCollector _collector;
    private readonly ISummaryService _summaryService;
    private readonly IContentRepository _repository;
    private readonly ILogger<CollectAndSummarizeService> _logger;

    public CollectAndSummarizeService(
        IContentCollector collector,
        ISummaryService summaryService,
        IContentRepository repository,
        ILogger<CollectAndSummarizeService> logger) {
        _collector = collector;
        _summaryService = summaryService;
        _repository = repository;
        _logger = logger;
    }

    public async Task<(IReadOnlyList<ContentItem> Items, GameSummary Summary)> RunAsync(
        string gameName, CancellationToken cancellationToken = default) {
        _logger.LogInformation("Collect+summarize started for {Game}", gameName);

        var items = await _collector.CollectAsync(gameName, cancellationToken);
        await _summaryService.TranslateSnippetsAsync(items, cancellationToken);
        await _repository.SaveAsync(gameName, items, cancellationToken);

        var summary = await _summaryService.GenerateAsync(gameName, items, cancellationToken);
        await _repository.SaveSummaryAsync(gameName, summary, cancellationToken);

        _logger.LogInformation("Collect+summarize finished for {Game}: {Count} items", gameName, items.Count);
        return (items, summary);
    }
}
