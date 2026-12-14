namespace GameNewsAggregator.Sources.Reddit;

using System.Text.Json;
using GameNewsAggregator.Configuration;
using GameNewsAggregator.Models;
using GameNewsAggregator.Sources.Reddit.Models;
using Microsoft.Extensions.Options;

/// <summary>
/// Адаптер для сбора постов с Reddit через бесплатный Arctic Shift API.
/// Использует варианты названия игры из конфигурации Games.
/// </summary>
public class RedditAdapter : SourceAdapterBase
{
    private readonly IOptionsMonitor<GamesOptions> _gamesOptions;
    private const string ArcticShiftPosts = "https://arctic-shift.photon-reddit.com/api/posts/search";
    private const string ArcticShiftComments = "https://arctic-shift.photon-reddit.com/api/comments/search";
    private const string PullPushPosts = "https://api.pullpush.io/reddit/search/submission/";
    private const string PullPushComments = "https://api.pullpush.io/reddit/search/comment/";

    /// <inheritdoc />
    public override string Name => "Reddit";

    /// <inheritdoc />
    public override bool IsEnabled => Options.CurrentValue.Reddit.Enabled;

    /// <summary>
    /// Создаёт экземпляр адаптера Reddit.
    /// </summary>
    public RedditAdapter(
        IOptionsMonitor<SourceOptions> options,
        IOptionsMonitor<GamesOptions> gamesOptions,
        IHttpClientFactory httpClientFactory,
        ILogger<RedditAdapter> logger)
        : base(options, httpClientFactory, logger)
    {
        _gamesOptions = gamesOptions;
    }

    /// <inheritdoc />
    public override async Task<IReadOnlyList<ContentItem>> CollectAsync(string gameName, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
            return Array.Empty<ContentItem>();

        var searchTerms = GetSearchTerms(gameName);
        if (searchTerms.Count == 0)
        {
            Logger.LogWarning("No search terms found for game {Game}", gameName);
            return Array.Empty<ContentItem>();
        }

        var subreddits = Options.CurrentValue.Reddit.Subreddits;
        if (subreddits.Count == 0)
        {
            Logger.LogWarning("No subreddits configured for Reddit adapter");
            return Array.Empty<ContentItem>();
        }

        var results = new List<ContentItem>();
        var client = CreateHttpClient();
        client.Timeout = TimeSpan.FromSeconds(30);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("GameNewsAggregator/1.0 (news-aggregator)");

        // Минимум запросов: 1–2 термина × сабреддиты
        var terms = searchTerms
            .Select(SanitizeTerm)
            .Where(t => t.Length >= 3)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(2)
            .ToList();

        var consecutiveFailures = 0;
        const int maxFailures = 3;

        foreach (var term in terms)
        {
            if (consecutiveFailures >= maxFailures)
            {
                Logger.LogWarning("Reddit circuit breaker: stopping after {Count} consecutive failures", consecutiveFailures);
                break;
            }

            foreach (var subreddit in subreddits)
            {
                if (consecutiveFailures >= maxFailures)
                    break;

                // Посты
                var postsOk = await TrySearchAsync(
                    () => SearchPostsAsync(client, term, subreddit, gameName, cancellationToken),
                    term, subreddit, "posts", results, cancellationToken);
                if (!postsOk) consecutiveFailures++; else consecutiveFailures = 0;

                if (consecutiveFailures >= maxFailures) break;
                await Task.Delay(2000, cancellationToken);

                // Комментарии
                var commentsOk = await TrySearchAsync(
                    () => SearchCommentsAsync(client, term, subreddit, gameName, cancellationToken),
                    term, subreddit, "comments", results, cancellationToken);
                if (!commentsOk) consecutiveFailures++; else consecutiveFailures = 0;

                if (consecutiveFailures >= maxFailures) break;
                await Task.Delay(2000, cancellationToken);
            }
        }

        return results.DistinctBy(i => i.ExternalId).ToList();
    }

    private async Task<bool> TrySearchAsync(
        Func<Task<List<ContentItem>>> search,
        string term,
        string subreddit,
        string kind,
        List<ContentItem> results,
        CancellationToken cancellationToken)
    {
        try
        {
            var items = await search();
            results.AddRange(items);
            Logger.LogInformation("Reddit {Kind} '{Term}' in r/{Subreddit}: {Count}", kind, term, subreddit, items.Count);
            return true;
        }
        catch (HttpRequestException ex) when (
            ex.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity ||
            ex.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
        {
            Logger.LogWarning("Reddit {Status} for {Kind} '{Term}' in r/{Subreddit} — skipping",
                (int)(ex.StatusCode ?? 0), kind, term, subreddit);
            return false;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed Reddit {Kind} search for '{Term}' in r/{Subreddit}", kind, term, subreddit);
            return false;
        }
    }

    /// <summary>
    /// Убирает спецсимволы, которые ломают Arctic Shift.
    /// </summary>
    private static string SanitizeTerm(string term)
    {
        return term
            .Replace("'", "")
            .Replace("\"", "")
            .Replace(":", " ")
            .Replace("  ", " ")
            .Trim();
    }

    /// <summary>
    /// Получает все варианты названия игры из конфигурации.
    /// Место, где задаётся фильтр поиска: секция "Games" в appsettings.json.
    /// </summary>
    private List<string> GetSearchTerms(string gameName)
    {
        var config = _gamesOptions.CurrentValue.Games
            .FirstOrDefault(g => string.Equals(g.Name, gameName, StringComparison.OrdinalIgnoreCase));

        if (config == null)
            return new List<string> { gameName };

        var terms = new List<string> { config.Name };
        terms.AddRange(config.Variants);
        return terms.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private async Task<List<ContentItem>> SearchPostsAsync(
        HttpClient client,
        string term,
        string subreddit,
        string gameName,
        CancellationToken cancellationToken)
    {
        // Сначала Arctic Shift
        var arcticUrl = $"{ArcticShiftPosts}?subreddit={Uri.EscapeDataString(subreddit)}&title={Uri.EscapeDataString(term)}&limit=25&sort=desc";
        var items = await TryFetchPostsAsync(client, arcticUrl, "ArcticShift", term, subreddit, gameName, cancellationToken);
        if (items != null)
            return items;

        // Fallback: PullPush
        Logger.LogInformation("Falling back to PullPush for posts '{Term}' in r/{Subreddit}", term, subreddit);
        var pullUrl = $"{PullPushPosts}?q={Uri.EscapeDataString(term)}&subreddit={Uri.EscapeDataString(subreddit)}&size=25&sort=desc";
        items = await TryFetchPostsAsync(client, pullUrl, "PullPush", term, subreddit, gameName, cancellationToken);
        return items ?? new List<ContentItem>();
    }

    private async Task<List<ContentItem>?> TryFetchPostsAsync(
        HttpClient client,
        string url,
        string source,
        string term,
        string subreddit,
        string gameName,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await client.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                Logger.LogWarning("{Source} posts {Status} for '{Term}' in r/{Subreddit}: {Body}",
                    source, (int)response.StatusCode, term, subreddit, body.Length > 150 ? body[..150] : body);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var searchResult = JsonSerializer.Deserialize<ArcticShiftResponse>(json);

            if (searchResult?.Data == null)
                return new List<ContentItem>();

            return searchResult.Data
                .Where(p => !string.IsNullOrWhiteSpace(p.Id))
                .Select(p => MapToContentItem(p, gameName))
                .ToList();
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "{Source} posts failed for '{Term}' in r/{Subreddit}", source, term, subreddit);
            return null;
        }
    }

    private async Task<List<ContentItem>> SearchCommentsAsync(
        HttpClient client,
        string term,
        string subreddit,
        string gameName,
        CancellationToken cancellationToken)
    {
        // Сначала Arctic Shift
        var arcticUrl = $"{ArcticShiftComments}?subreddit={Uri.EscapeDataString(subreddit)}&body={Uri.EscapeDataString(term)}&limit=25&sort=desc";
        var items = await TryFetchCommentsAsync(client, arcticUrl, "ArcticShift", term, subreddit, gameName, cancellationToken);
        if (items != null)
            return items;

        // Fallback: PullPush
        Logger.LogInformation("Falling back to PullPush for comments '{Term}' in r/{Subreddit}", term, subreddit);
        var pullUrl = $"{PullPushComments}?q={Uri.EscapeDataString(term)}&subreddit={Uri.EscapeDataString(subreddit)}&size=25&sort=desc";
        items = await TryFetchCommentsAsync(client, pullUrl, "PullPush", term, subreddit, gameName, cancellationToken);
        return items ?? new List<ContentItem>();
    }

    private async Task<List<ContentItem>?> TryFetchCommentsAsync(
        HttpClient client,
        string url,
        string source,
        string term,
        string subreddit,
        string gameName,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await client.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                Logger.LogWarning("{Source} comments {Status} for '{Term}' in r/{Subreddit}: {Body}",
                    source, (int)response.StatusCode, term, subreddit, body.Length > 150 ? body[..150] : body);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var searchResult = JsonSerializer.Deserialize<ArcticShiftCommentResponse>(json);

            if (searchResult?.Data == null)
                return new List<ContentItem>();

            return searchResult.Data
                .Where(c => !string.IsNullOrWhiteSpace(c.Id))
                .Select(c => MapCommentToContentItem(c, gameName))
                .ToList();
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "{Source} comments failed for '{Term}' in r/{Subreddit}", source, term, subreddit);
            return null;
        }
    }

    private ContentItem MapCommentToContentItem(ArcticShiftComment comment, string gameName)
    {
        var id = comment.Id!;
        var linkId = comment.LinkId?.Replace("t3_", "") ?? id;

        return new ContentItem
        {
            Source = Name,
            ExternalId = id,
            Url = $"https://www.reddit.com/comments/{linkId}/_/{id}",
            Title = Truncate(comment.Body, 100),
            ContentSnippet = Truncate(comment.Body, 500),
            Author = comment.Author,
            PublishedAt = comment.CreatedUtc.HasValue
                ? DateTimeOffset.FromUnixTimeSeconds(comment.CreatedUtc.Value).UtcDateTime
                : null,
            GameName = gameName,
            IsComment = true,
            ParentExternalId = linkId,
            ThreadUrl = $"https://www.reddit.com/comments/{linkId}"
        };
    }

    private ContentItem MapToContentItem(ArcticShiftPost post, string gameName)
    {
        var id = post.Id!;
        return new ContentItem
        {
            Source = Name,
            ExternalId = id,
            Url = $"https://www.reddit.com/comments/{id}",
            Title = post.Title ?? string.Empty,
            ContentSnippet = Truncate(post.Selftext, 500),
            Author = post.Author,
            PublishedAt = post.CreatedUtc.HasValue
                ? DateTimeOffset.FromUnixTimeSeconds(post.CreatedUtc.Value).UtcDateTime
                : null,
            GameName = gameName
        };
    }

    private static string Truncate(string? text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            return text ?? string.Empty;
        return text[..maxLength] + "...";
    }
}
