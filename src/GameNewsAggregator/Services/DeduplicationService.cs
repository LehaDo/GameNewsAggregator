namespace GameNewsAggregator.Services;

using System.Security.Cryptography;
using System.Text;
using GameNewsAggregator.Models;

/// <summary>
/// Сервис дедупликации материалов по хешу URL + Title + Snippet.
/// </summary>
public class DeduplicationService : IDeduplicationService
{
    /// <inheritdoc />
    public IReadOnlyList<ContentItem> Deduplicate(IEnumerable<ContentItem> items)
    {
        var seen = new HashSet<string>();
        var result = new List<ContentItem>();

        foreach (var item in items)
        {
            item.ContentHash = ComputeHash(item);
            if (seen.Add(item.ContentHash))
                result.Add(item);
        }

        return result;
    }

    private static string ComputeHash(ContentItem item)
    {
        var raw = $"{item.Url}|{item.Title}|{item.ContentSnippet ?? ""}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes);
    }
}
