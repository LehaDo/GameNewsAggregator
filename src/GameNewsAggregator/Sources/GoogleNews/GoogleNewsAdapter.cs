namespace GameNewsAggregator.Sources.GoogleNews;

using System.ServiceModel.Syndication;
using System.Xml;
using GameNewsAggregator.Configuration;
using GameNewsAggregator.Models;
using Microsoft.Extensions.Options;

/// <summary>
/// Адаптер для сбора новостей через Google News RSS.
/// Бесплатный, без ключа. Ищет по названию игры и вариантам.
/// </summary>
public class GoogleNewsAdapter : SourceAdapterBase {
    private readonly IOptionsMonitor<GamesOptions> _gamesOptions;
    private const string BaseUrl = "https://news.google.com/rss/search";

    /// <inheritdoc />
    public override string Name => "GoogleNews";

    /// <inheritdoc />
    public override bool IsEnabled => Options.CurrentValue.GoogleNews.Enabled;

    /// <summary>
    /// Создаёт экземпляр адаптера Google News.
    /// </summary>
    public GoogleNewsAdapter(
        IOptionsMonitor<SourceOptions> options,
        IOptionsMonitor<GamesOptions> gamesOptions,
        IHttpClientFactory httpClientFactory,
        ILogger<GoogleNewsAdapter> logger)
        : base(options, httpClientFactory, logger) {
        _gamesOptions = gamesOptions;
    }

    /// <inheritdoc />
    public override async Task<IReadOnlyList<ContentItem>> CollectAsync(string gameName, CancellationToken cancellationToken = default) {
        if (!IsEnabled)
            return Array.Empty<ContentItem>();

        var searchTerms = GetSearchTerms(gameName);
        if (searchTerms.Count == 0) {
            Logger.LogWarning("No search terms found for game {Game}", gameName);
            return Array.Empty<ContentItem>();
        }

        var results = new List<ContentItem>();
        var client = CreateHttpClient();
        client.Timeout = TimeSpan.FromSeconds(30);
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (compatible; GameNewsAggregator/1.0)");

        // Ограничиваем количество запросов
        foreach (var term in searchTerms.Take(3)) {
            try {
                var items = await SearchAsync(client, term, gameName, cancellationToken);
                results.AddRange(items);
                Logger.LogInformation("Google News '{Term}': {Count} items", term, items.Count);
            } catch (Exception ex) {
                Logger.LogError(ex, "Failed Google News search for '{Term}'", term);
            }

            await Task.Delay(500, cancellationToken);
        }

        return results.DistinctBy(i => i.Url).ToList();
    }

    /// <summary>
    /// Получает варианты названия игры из конфигурации.
    /// </summary>
    private List<string> GetSearchTerms(string gameName) {
        var config = _gamesOptions.CurrentValue.Games
            .FirstOrDefault(g => string.Equals(g.Name, gameName, StringComparison.OrdinalIgnoreCase));

        if (config == null)
            return new List<string> { gameName };

        var terms = new List<string> { config.Name };
        terms.AddRange(config.Variants.Take(2));
        return terms.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private async Task<List<ContentItem>> SearchAsync(
        HttpClient client,
        string term,
        string gameName,
        CancellationToken cancellationToken) {
        var query = Uri.EscapeDataString($"\"{term}\"");
        var url = $"{BaseUrl}?q={query}&hl=en-US&gl=US&ceid=US:en";

        var response = await client.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var xmlReader = XmlReader.Create(stream);
        var feed = SyndicationFeed.Load(xmlReader);

        var items = new List<ContentItem>();

        foreach (var item in feed.Items.Take(15)) {
            var rawTitle = item.Title?.Text ?? string.Empty;
            var title = CleanTitle(rawTitle);
            var snippet = item.Summary?.Text ?? string.Empty;
            var link = item.Links.FirstOrDefault()?.Uri?.ToString() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(link))
                continue;
            if (!IsAboutGame(title + " " + snippet, gameName))
                continue;

            // Google News ссылки редиректят — берём как есть
            var source = ExtractSource(item);

            items.Add(new ContentItem {
                Source = Name,
                ExternalId = item.Id ?? link,
                Url = link,
                Title = title,
                ContentSnippet = item.Summary?.Text,
                Author = source,
                PublishedAt = item.PublishDate.UtcDateTime,
                GameName = gameName
            });
        }

        return items;
    }

    private bool IsAboutGame(string text, string gameName) {
        var config = _gamesOptions.CurrentValue.Games
            .FirstOrDefault(g => string.Equals(g.Name, gameName, StringComparison.OrdinalIgnoreCase));

        var needles = new List<string> { gameName };
        if (config != null)
            needles.AddRange(config.Variants);

        var hay = text.ToLowerInvariant();
        return needles
            .Where(n => !string.IsNullOrWhiteSpace(n) && n.Length >= 8)
            .Any(n => hay.Contains(n.ToLowerInvariant()));
    }

    private static string? ExtractSource(SyndicationItem item) {
        // Google News кладёт источник в title после " - "
        var title = item.Title?.Text ?? "";
        var dashIndex = title.LastIndexOf(" - ");
        if (dashIndex > 0 && dashIndex < title.Length - 3)
            return title[(dashIndex + 3)..];
        return null;
    }

    private static string CleanTitle(string title) {
        // Убираем " - Source" из конца
        var dashIndex = title.LastIndexOf(" - ");
        if (dashIndex > 0)
            return title[..dashIndex];
        return title;
    }
}
