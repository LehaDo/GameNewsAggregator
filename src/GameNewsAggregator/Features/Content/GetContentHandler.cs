using GameNewsAggregator.Configuration;
using GameNewsAggregator.Models;
using GameNewsAggregator.Services;
using GameNewsAggregator.Storage;
using MediatR;
using Microsoft.Extensions.Options;

namespace GameNewsAggregator.Features.Content;

/// <summary>
/// Обработчик запроса сырых материалов.
/// При отсутствии перевода дописывает его и сохраняет.
/// </summary>
public class GetContentHandler : IRequestHandler<GetContentQuery, IReadOnlyList<ContentItem>> {
    private readonly IContentRepository _repository;
    private readonly ISummaryService _summaryService;
    private readonly IOptionsMonitor<GamesOptions> _gamesOptions;

    public GetContentHandler(
        IContentRepository repository,
        ISummaryService summaryService,
        IOptionsMonitor<GamesOptions> gamesOptions) {
        _repository = repository;
        _summaryService = summaryService;
        _gamesOptions = gamesOptions;
    }

    public async Task<IReadOnlyList<ContentItem>> Handle(GetContentQuery request, CancellationToken cancellationToken) {
        if (!IsGameAllowed(request.GameName))
            throw new InvalidOperationException($"Игра '{request.GameName}' не в белом списке.");

        var items = await _repository.GetByGameAsync(request.GameName, cancellationToken);
        var list = items.ToList();

        if (list.Any(i => !string.IsNullOrWhiteSpace(i.ContentSnippet) && string.IsNullOrWhiteSpace(i.TranslatedSnippet))) {
            await _summaryService.TranslateSnippetsAsync(list, cancellationToken);
            await _repository.SaveAsync(request.GameName, list, cancellationToken);
        }

        return list;
    }

    private bool IsGameAllowed(string gameName) =>
        _gamesOptions.CurrentValue.Games.Any(g =>
            string.Equals(g.Name, gameName, StringComparison.OrdinalIgnoreCase));
}
