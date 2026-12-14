using GameNewsAggregator.Models;

namespace GameNewsAggregator.Services;

/// <summary>
/// Склеивает карточки с похожими заголовками после пакетной генерации.
/// </summary>
public class TopicMergeService
{
    /// <summary>
    /// Объединяет карточки с похожими заголовками. Ссылки и факты складываются.
    /// </summary>
    public IReadOnlyList<TopicCard> MergeSimilar(IEnumerable<TopicCard> topics, double threshold = 0.45)
    {
        var list = topics.Where(t => !string.IsNullOrWhiteSpace(t.Title)).ToList();
        var merged = new List<TopicCard>();
        var used = new bool[list.Count];

        for (var i = 0; i < list.Count; i++)
        {
            if (used[i]) continue;

            var baseCard = Clone(list[i]);
            used[i] = true;

            for (var j = i + 1; j < list.Count; j++)
            {
                if (used[j]) continue;
                if (AreSimilar(baseCard.Title, list[j].Title, threshold))
                {
                    MergeInto(baseCard, list[j]);
                    used[j] = true;
                }
            }

            merged.Add(baseCard);
        }

        return merged;
    }

    private static bool AreSimilar(string a, string b, double threshold)
    {
        var na = Normalize(a);
        var nb = Normalize(b);
        if (na == nb) return true;
        if (na.Length < 8 || nb.Length < 8) return false;

        var ta = Tokenize(na);
        var tb = Tokenize(nb);
        if (ta.Count == 0 || tb.Count == 0) return false;

        var inter = ta.Intersect(tb).Count();
        var union = ta.Union(tb).Count();
        return union > 0 && (double)inter / union >= threshold;
    }

    private static void MergeInto(TopicCard target, TopicCard other)
    {
        if (other.Summary.Length > target.Summary.Length && !other.Summary.StartsWith("Только заголовок"))
            target.Summary = other.Summary;

        if (!string.IsNullOrWhiteSpace(other.CommentsSummary) &&
            (other.CommentsSummary.Length > (target.CommentsSummary?.Length ?? 0)))
            target.CommentsSummary = other.CommentsSummary;

        if (other.PublishedAt.HasValue && (!target.PublishedAt.HasValue || other.PublishedAt < target.PublishedAt))
            target.PublishedAt = other.PublishedAt;

        if (!other.TitleOnly)
            target.TitleOnly = false;

        target.ConfirmedFacts = target.ConfirmedFacts
            .Concat(other.ConfirmedFacts)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        target.OpinionsAndBugs = target.OpinionsAndBugs
            .Concat(other.OpinionsAndBugs)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var seenUrls = new HashSet<string>(target.Links.Select(l => l.Url), StringComparer.OrdinalIgnoreCase);
        foreach (var link in other.Links)
        {
            if (!string.IsNullOrWhiteSpace(link.Url) && seenUrls.Add(link.Url))
                target.Links.Add(link);
        }
    }

    private static TopicCard Clone(TopicCard t) => new()
    {
        Title = t.Title,
        Type = t.Type,
        Summary = t.Summary,
        TitleOnly = t.TitleOnly,
        PublishedAt = t.PublishedAt,
        CommentsSummary = t.CommentsSummary,
        ConfirmedFacts = t.ConfirmedFacts.ToList(),
        OpinionsAndBugs = t.OpinionsAndBugs.ToList(),
        Links = t.Links.Select(l => new SourceLink { Source = l.Source, Url = l.Url, Label = l.Label }).ToList()
    };

    private static string Normalize(string s)
    {
        var cleaned = s.ToLowerInvariant()
            .Replace('_', ' ')
            .Replace('-', ' ');
        return new string(cleaned.Where(c => char.IsLetterOrDigit(c) || char.IsWhiteSpace(c)).ToArray());
    }

    private static HashSet<string> Tokenize(string s) =>
        s.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 2)
            .ToHashSet();
}
