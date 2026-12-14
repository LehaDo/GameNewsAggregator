namespace GameNewsAggregator.Services;

using GameNewsAggregator.Models;

/// <summary>
/// Базовая реализация фильтра репостов.
/// Официальные источники используются только как эталон.
/// В результат попадают только материалы от сторонних авторов,
/// которые не являются чистыми репостами официального контента.
/// </summary>
public class RepostFilterService : IRepostFilterService
{
    private readonly ILogger<RepostFilterService> _logger;

    public RepostFilterService(ILogger<RepostFilterService> logger)
    {
        _logger = logger;
    }

    public IReadOnlyList<ContentItem> FilterReposts(IEnumerable<ContentItem> items, GameSearchConfig? gameConfig)
    {
        if (gameConfig?.OfficialSources == null || gameConfig.OfficialSources.Count == 0)
            return items.ToList();

        var officialIdentifiers = gameConfig.OfficialSources
            .Select(s => s.Identifier.ToLowerInvariant())
            .ToHashSet();

        var officialItems = new List<ContentItem>();
        var thirdPartyItems = new List<ContentItem>();

        // Разделяем официальные и сторонние материалы
        foreach (var item in items)
        {
            if (IsOfficial(item, officialIdentifiers))
                officialItems.Add(item);
            else
                thirdPartyItems.Add(item);
        }

        // Из сторонних оставляем только те, что не являются чистыми репостами
        var result = new List<ContentItem>();
        foreach (var item in thirdPartyItems)
        {
            if (IsPureRepost(item, officialItems))
            {
                _logger.LogDebug("Filtered pure repost: {Title}", item.Title);
                continue;
            }

            result.Add(item);
        }

        return result;
    }

    private static bool IsOfficial(ContentItem item, HashSet<string> officialIdentifiers)
    {
        var author = item.Author?.ToLowerInvariant() ?? string.Empty;
        var url = item.Url.ToLowerInvariant();
        var title = item.Title.ToLowerInvariant();

        return officialIdentifiers.Any(id =>
            author.Contains(id) ||
            url.Contains(id) ||
            // Зеркала и репосты часто содержат домен в тексте
            title.Contains(id));
    }

    private static bool IsPureRepost(ContentItem item, List<ContentItem> officialItems)
    {
        var itemTitle = Normalize(item.Title);
        var itemSnippet = Normalize(item.ContentSnippet ?? string.Empty);
        var itemTokens = Tokenize(itemTitle + " " + itemSnippet);

        foreach (var official in officialItems)
        {
            var officialTitle = Normalize(official.Title);
            var officialSnippet = Normalize(official.ContentSnippet ?? string.Empty);
            var officialTokens = Tokenize(officialTitle + " " + officialSnippet);

            // Точное совпадение заголовка
            if (itemTitle == officialTitle)
                return true;

            // Высокое пересечение токенов (Jaccard)
            if (itemTokens.Count > 0 && officialTokens.Count > 0)
            {
                var intersection = itemTokens.Intersect(officialTokens).Count();
                var union = itemTokens.Union(officialTokens).Count();
                var jaccard = (double)intersection / union;
                if (jaccard > 0.75)
                    return true;
            }

            // Levenshtein как fallback для коротких текстов
            if (LevenshteinSimilarity(itemSnippet, officialSnippet) > 0.85)
                return true;
        }

        return false;
    }

    private static HashSet<string> Tokenize(string text)
    {
        return text.Split(new[] { ' ', ',', '.', '!', '?', ';', ':', '\n', '\r' },
                StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.ToLowerInvariant())
            .Where(t => t.Length > 2)
            .ToHashSet();
    }

    private static string Normalize(string text)
    {
        return text.Trim().ToLowerInvariant()
            .Replace("  ", " ");
    }

    private static double LevenshteinSimilarity(string a, string b)
    {
        if (string.IsNullOrEmpty(a) && string.IsNullOrEmpty(b)) return 1.0;
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return 0.0;

        var distance = LevenshteinDistance(a, b);
        var maxLen = Math.Max(a.Length, b.Length);
        return 1.0 - (double)distance / maxLen;
    }

    private static int LevenshteinDistance(string a, string b)
    {
        var m = a.Length;
        var n = b.Length;
        var d = new int[m + 1, n + 1];

        for (var i = 0; i <= m; i++) d[i, 0] = i;
        for (var j = 0; j <= n; j++) d[0, j] = j;

        for (var i = 1; i <= m; i++)
        {
            for (var j = 1; j <= n; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(
                    Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost);
            }
        }

        return d[m, n];
    }
}
