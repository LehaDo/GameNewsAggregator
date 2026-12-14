namespace GameNewsAggregator.Sources.Rss;

using System.ServiceModel.Syndication;
using System.Xml;
using GameNewsAggregator.Configuration;
using GameNewsAggregator.Models;
using Microsoft.Extensions.Options;

/// <summary>
/// Адаптер для сбора материалов из RSS-лент игровых сайтов и блогов.
/// Фильтрует по названию игры и её вариантам из конфигурации.
/// </summary>
public class RssBlogsAdapter : SourceAdapterBase
{
    private readonly IOptionsMonitor<GamesOptions> _gamesOptions;

    /// <inheritdoc />
    public override string Name => "RssBlogs";

    /// <inheritdoc />
    public override bool IsEnabled => Options.CurrentValue.RssBlogs.Enabled;

    /// <summary>
    /// Создаёт экземпляр адаптера RSS.
    /// </summary>
    public RssBlogsAdapter(
        IOptionsMonitor<SourceOptions> options,
        IOptionsMonitor<GamesOptions> gamesOptions,
        IHttpClientFactory httpClientFactory,
        ILogger<RssBlogsAdapter> logger)
        : base(options, httpClientFactory, logger)
    {
        _gamesOptions = gamesOptions;
    }

    /// <inheritdoc />
    public override async Task<IReadOnlyList<ContentItem>> CollectAsync(string gameName, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
            return Array.Empty<ContentItem>();

        var feeds = Options.CurrentValue.RssBlogs.Feeds;
        if (feeds.Count == 0)
        {
            Logger.LogWarning("No RSS feeds configured");
            return Array.Empty<ContentItem>();
        }

        var searchTerms = GetSearchTerms(gameName);
        if (searchTerms.Count == 0)
        {
            Logger.LogWarning("No search terms found for game {Game}", gameName);
            return Array.Empty<ContentItem>();
        }

        var results = new List<ContentItem>();
        var client = CreateHttpClient();
        client.Timeout = TimeSpan.FromSeconds(30);
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (compatible; GameNewsAggregator/1.0; +https://github.com/gamenews)");

        foreach (var feedUrl in feeds)
        {
            try
            {
                var items = await FetchAndFilterFeedAsync(client, feedUrl, gameName, searchTerms, cancellationToken);
                results.AddRange(items);
                Logger.LogInformation("RSS feed {Feed} returned {Count} items for {Game}", feedUrl, items.Count, gameName);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to process RSS feed {Feed}", feedUrl);
            }
        }

        return results;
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
        {
            // Если игра не найдена в конфиге — используем только переданное имя
            return new List<string> { gameName };
        }

        var terms = new List<string> { config.Name };
        terms.AddRange(config.Variants);
        return terms.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private async Task<List<ContentItem>> FetchAndFilterFeedAsync(
        HttpClient client,
        string feedUrl,
        string gameName,
        List<string> searchTerms,
        CancellationToken cancellationToken)
    {
        var response = await client.GetAsync(feedUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var xmlReader = XmlReader.Create(stream);
        var feed = SyndicationFeed.Load(xmlReader);

        var items = new List<ContentItem>();

        foreach (var item in feed.Items)
        {
            var title = item.Title?.Text ?? string.Empty;
            var summary = item.Summary?.Text ?? string.Empty;
            var content = (title + " " + summary).ToLowerInvariant();

            // Фильтрация по любому из вариантов названия
            if (!searchTerms.Any(term => content.Contains(term.ToLowerInvariant())))
                continue;

            var link = item.Links.FirstOrDefault()?.Uri?.ToString() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(link))
                continue;

            items.Add(new ContentItem
            {
                Source = Name,
                ExternalId = item.Id ?? link,
                Url = link,
                Title = title,
                ContentSnippet = Truncate(summary, 500),
                Author = item.Authors.FirstOrDefault()?.Name,
                PublishedAt = item.PublishDate.UtcDateTime,
                GameName = gameName
            });
        }

        return items;
    }

    private static string Truncate(string? text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            return text ?? string.Empty;
        return text[..maxLength] + "...";
    }
}
