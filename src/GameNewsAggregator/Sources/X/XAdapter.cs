namespace GameNewsAggregator.Sources.X;

using System.Net.Http.Headers;
using System.Text.Json;
using GameNewsAggregator.Configuration;
using GameNewsAggregator.Models;
using GameNewsAggregator.Sources.X.Models;
using Microsoft.Extensions.Options;

/// <summary>
/// Адаптер для сбора постов и ответов с X (Twitter) через X API v2.
/// По умолчанию отключён. Требует Bearer Token (платный доступ).
/// </summary>
public class XAdapter : SourceAdapterBase
{
    private readonly IOptionsMonitor<GamesOptions> _gamesOptions;
    private const string SearchUrl = "https://api.x.com/2/tweets/search/recent";

    /// <inheritdoc />
    public override string Name => "X";

    /// <inheritdoc />
    public override bool IsEnabled => Options.CurrentValue.X.Enabled;

    /// <summary>
    /// Создаёт экземпляр адаптера X.
    /// </summary>
    public XAdapter(
        IOptionsMonitor<SourceOptions> options,
        IOptionsMonitor<GamesOptions> gamesOptions,
        IHttpClientFactory httpClientFactory,
        ILogger<XAdapter> logger)
        : base(options, httpClientFactory, logger)
    {
        _gamesOptions = gamesOptions;
    }

    /// <inheritdoc />
    public override async Task<IReadOnlyList<ContentItem>> CollectAsync(string gameName, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
            return Array.Empty<ContentItem>();

        var bearerToken = Options.CurrentValue.X.ApiKey;
        if (string.IsNullOrWhiteSpace(bearerToken))
        {
            Logger.LogWarning("X Bearer Token is not configured");
            return Array.Empty<ContentItem>();
        }

        var searchTerms = GetSearchTerms(gameName);
        if (searchTerms.Count == 0)
            return Array.Empty<ContentItem>();

        // Формируем запрос с OR по вариантам
        var query = string.Join(" OR ", searchTerms.Select(t => $"\"{t}\""));
        Logger.LogInformation("Collecting X content for {Game} with query: {Query}", gameName, query);

        try
        {
            var client = CreateHttpClient();
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

            var url = $"{SearchUrl}?query={Uri.EscapeDataString(query)}&max_results=50&tweet.fields=created_at,author_id,text,conversation_id&expansions=author_id&user.fields=username";
            var response = await client.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var searchResult = JsonSerializer.Deserialize<XSearchResponse>(json);

            if (searchResult?.Data == null || searchResult.Data.Count == 0)
                return Array.Empty<ContentItem>();

            var users = searchResult.Includes?.Users?
                .ToDictionary(u => u.Id ?? "", u => u.Username) ?? new Dictionary<string, string?>();

            var items = searchResult.Data
                .Where(t => !string.IsNullOrWhiteSpace(t.Id))
                .Select(t => MapToContentItem(t, gameName, users))
                .ToList();

            Logger.LogInformation("X returned {Count} items for {Game}", items.Count, gameName);
            return items;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to collect X content for {Game}", gameName);
            return Array.Empty<ContentItem>();
        }
    }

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

    private ContentItem MapToContentItem(XTweet tweet, string gameName, Dictionary<string, string?> users)
    {
        var id = tweet.Id!;
        var isReply = !string.IsNullOrEmpty(tweet.ConversationId) && tweet.ConversationId != id;
        var username = users.TryGetValue(tweet.AuthorId ?? "", out var u) ? u : null;

        return new ContentItem
        {
            Source = Name,
            ExternalId = id,
            Url = $"https://x.com/i/status/{id}",
            Title = Truncate(tweet.Text, 100),
            ContentSnippet = tweet.Text,
            Author = username,
            PublishedAt = tweet.CreatedAt,
            GameName = gameName,
            IsComment = isReply,
            ParentExternalId = isReply ? tweet.ConversationId : null,
            ThreadUrl = isReply ? $"https://x.com/i/status/{tweet.ConversationId}" : null
        };
    }

    private static string Truncate(string? text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            return text ?? string.Empty;
        return text[..maxLength] + "...";
    }
}
