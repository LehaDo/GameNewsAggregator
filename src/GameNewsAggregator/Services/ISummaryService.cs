namespace GameNewsAggregator.Services;

using GameNewsAggregator.Models;

/// <summary>
/// Сервис генерации кратких выжимок через LLM.
/// </summary>
public interface ISummaryService {
    /// <summary>
    /// Генерирует выжимку по собранным материалам.
    /// </summary>
    Task<GameSummary> GenerateAsync(string gameName, IReadOnlyList<ContentItem> items, CancellationToken cancellationToken = default);

    /// <summary>
    /// Переводит фрагменты материалов на русский. Заголовки не трогает.
    /// </summary>
    Task TranslateSnippetsAsync(IReadOnlyList<ContentItem> items, CancellationToken cancellationToken = default);
}
