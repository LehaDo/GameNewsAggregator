namespace GameNewsAggregator.Sources.YouTube;

using System.Text.Json;
using GameNewsAggregator.Configuration;
using GameNewsAggregator.Models;
using GameNewsAggregator.Sources.YouTube.Models;
using Microsoft.Extensions.Options;

/// <summary>
/// Адаптер для сбора видео с YouTube через YouTube Data API v3.
/// Использует варианты названия игры из конфигурации Games.
/// </summary>
public class YouTubeAdapter : SourceAdapterBase {
    private readonly IOptionsMonitor<GamesOptions> _gamesOptions;
    private const string SearchUrl = "https://www.googleapis.com/youtube/v3/search";

    /// <inheritdoc />
    public override string Name => "YouTube";

    /// <inheritdoc />
    public override bool IsEnabled => Options.CurrentValue.YouTube.Enabled;

    /// <summary>
    /// Создаёт экземпляр адаптера YouTube.
    /// </summary>
    public YouTubeAdapter(
        IOptionsMonitor<SourceOptions> options,
        IOptionsMonitor<GamesOptions> gamesOptions,
        IHttpClientFactory httpClientFactory,
        ILogger<YouTubeAdapter> logger)
        : base(options, httpClientFactory, logger) {
        _gamesOptions = gamesOptions;
    }

    /// <inheritdoc />
    public override async Task<IReadOnlyList<ContentItem>> CollectAsync(string gameName, CancellationToken cancellationToken = default) {
        if (!IsEnabled)
            return Array.Empty<ContentItem>();

        var apiKey = Options.CurrentValue.YouTube.ApiKey;
        if (string.IsNullOrWhiteSpace(apiKey)) {
            Logger.LogWarning("YouTube API key is not configured");
            return Array.Empty<ContentItem>();
        }

        var searchTerms = GetSearchTerms(gameName);
        if (searchTerms.Count == 0) {
            Logger.LogWarning("No search terms found for game {Game}", gameName);
            return Array.Empty<ContentItem>();
        }

        // Формируем запрос с OR по вариантам (экономим квоту)
        var query = string.Join(" OR ", searchTerms.Select(t => $"\"{t}\""));
        Logger.LogInformation("Collecting YouTube content for {Game} with query: {Query}", gameName, query);

        try {
            var client = CreateHttpClient();
            client.Timeout = TimeSpan.FromSeconds(30);

            var url = $"{SearchUrl}?part=snippet&type=video&order=date&maxResults=50&q={Uri.EscapeDataString(query)}&key={apiKey}";
            var response = await client.GetAsync(url, cancellationToken);
            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            if (YouTubeQuota.IsExhausted(response.StatusCode, json)) {
                Logger.LogWarning("YouTube quota exhausted for {Game}. Stopping collection.", gameName);
                return Array.Empty<ContentItem>();
            }
            response.EnsureSuccessStatusCode();
            var searchResult = JsonSerializer.Deserialize<YouTubeSearchResponse>(json);

            if (searchResult?.Items == null || searchResult.Items.Count == 0)
                return Array.Empty<ContentItem>();

            var items = searchResult.Items
                .Where(i => i.Id?.VideoId != null)
                .Select(i => MapToContentItem(i, gameName))
                .ToList();

            // Собираем комментарии для первых видео (экономим квоту)
            var commentItems = new List<ContentItem>();
            foreach (var video in items.Take(5)) {
                try {
                    var comments = await FetchCommentsAsync(client, video.ExternalId, gameName, apiKey, cancellationToken);
                    commentItems.AddRange(comments);
                } catch (Exception ex) {
                    Logger.LogWarning(ex, "Failed to fetch comments for video {VideoId}", video.ExternalId);
                }
            }

            items.AddRange(commentItems);
            Logger.LogInformation("YouTube returned {Videos} videos and {Comments} comments for {Game}",
                items.Count - commentItems.Count, commentItems.Count, gameName);
            return items;
        } catch (Exception ex) {
            Logger.LogError(ex, "Failed to collect YouTube content for {Game}", gameName);
            return Array.Empty<ContentItem>();
        }
    }

    /// <summary>
    /// Получает все варианты названия игры из конфигурации.
    /// Место, где задаётся фильтр поиска: секция "Games" в appsettings.json.
    /// </summary>
    private List<string> GetSearchTerms(string gameName) {
        var config = _gamesOptions.CurrentValue.Games
            .FirstOrDefault(g => string.Equals(g.Name, gameName, StringComparison.OrdinalIgnoreCase));

        if (config == null)
            return new List<string> { gameName };

        var terms = new List<string> { config.Name };
        terms.AddRange(config.Variants);
        return terms.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private ContentItem MapToContentItem(YouTubeSearchItem item, string gameName) {
        var videoId = item.Id!.VideoId!;
        var snippet = item.Snippet!;

        return new ContentItem {
            Source = Name,
            ExternalId = videoId,
            Url = $"https://www.youtube.com/watch?v={videoId}",
            Title = snippet.Title ?? string.Empty,
            ContentSnippet = Truncate(snippet.Description, 500),
            Author = snippet.ChannelTitle,
            PublishedAt = snippet.PublishedAt,
            GameName = gameName
        };
    }

    private async Task<List<ContentItem>> FetchCommentsAsync(
        HttpClient client,
        string videoId,
        string gameName,
        string apiKey,
        CancellationToken cancellationToken) {
        var url = $"https://www.googleapis.com/youtube/v3/commentThreads?part=snippet&videoId={videoId}&maxResults=20&order=time&key={apiKey}";
        var response = await client.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return new List<ContentItem>();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var result = JsonSerializer.Deserialize<YouTubeCommentResponse>(json);

        if (result?.Items == null)
            return new List<ContentItem>();

        return result.Items
            .Where(c => c.Snippet?.TopLevelComment?.Snippet != null)
            .Select(c => {
                var snippet = c.Snippet!.TopLevelComment!.Snippet!;
                var commentId = c.Snippet.TopLevelComment.Id ?? Guid.NewGuid().ToString("N");
                return new ContentItem {
                    Source = Name,
                    ExternalId = commentId,
                    Url = $"https://www.youtube.com/watch?v={videoId}&lc={commentId}",
                    Title = Truncate(snippet.TextDisplay, 100),
                    ContentSnippet = Truncate(snippet.TextDisplay, 500),
                    Author = snippet.AuthorDisplayName,
                    PublishedAt = snippet.PublishedAt,
                    GameName = gameName,
                    IsComment = true,
                    ParentExternalId = videoId,
                    ThreadUrl = $"https://www.youtube.com/watch?v={videoId}"
                };
            })
            .ToList();
    }

    private static string Truncate(string? text, int maxLength) {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            return text ?? string.Empty;
        return text[..maxLength] + "...";
    }
}
