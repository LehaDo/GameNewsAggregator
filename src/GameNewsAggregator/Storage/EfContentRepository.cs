using System.Text.Json;
using GameNewsAggregator.Models;
using Microsoft.EntityFrameworkCore;

namespace GameNewsAggregator.Storage;

/// <summary>
/// Реализация репозитория на EF Core + SQLite.
/// </summary>
public class EfContentRepository : IContentRepository {
    private readonly AppDbContext _db;

    public EfContentRepository(AppDbContext db) {
        _db = db;
    }

    public async Task SaveAsync(string gameName, IEnumerable<ContentItem> items, CancellationToken cancellationToken = default) {
        var list = items.ToList();

        var existing = await _db.ContentItems
            .Where(i => i.GameName == gameName)
            .ToListAsync(cancellationToken);

        var existingByExternal = existing
            .Where(e => !string.IsNullOrEmpty(e.ExternalId))
            .GroupBy(e => e.ExternalId!)
            .ToDictionary(g => g.Key, g => g.First());

        foreach (var item in list) {
            if (string.IsNullOrEmpty(item.ExternalId)) {
                _db.ContentItems.Add(item);
                continue;
            }

            if (existingByExternal.TryGetValue(item.ExternalId, out var old)) {
                // Не изменился — не трогаем
                if (old.ContentHash == item.ContentHash) {
                    if (!string.IsNullOrWhiteSpace(item.TranslatedSnippet) &&
                        item.TranslatedSnippet != old.TranslatedSnippet) {
                        old.TranslatedSnippet = item.TranslatedSnippet;
                    }
                    continue;
                }

                // Изменился — обновляем поля
                old.Title = item.Title;
                old.ContentSnippet = item.ContentSnippet;
                old.TranslatedSnippet = item.TranslatedSnippet;
                old.Author = item.Author;
                old.Url = item.Url;
                old.PublishedAt = item.PublishedAt;
                old.ContentHash = item.ContentHash;
                old.CollectedAt = item.CollectedAt;
            } else {
                _db.ContentItems.Add(item);
            }
        }

        var meta = await _db.CollectionMetadata.FindAsync(new object[] { gameName }, cancellationToken);
        if (meta == null) {
            meta = new CollectionMetadata { GameName = gameName, LastCollectedAt = DateTime.UtcNow };
            _db.CollectionMetadata.Add(meta);
        } else {
            meta.LastCollectedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ContentItem>> GetByGameAsync(string gameName, CancellationToken cancellationToken = default) {
        return await _db.ContentItems
            .Where(i => i.GameName == gameName)
            .OrderByDescending(i => i.PublishedAt ?? i.CollectedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<DateTime?> GetLastCollectedAtAsync(string gameName, CancellationToken cancellationToken = default) {
        var meta = await _db.CollectionMetadata.FindAsync(new object[] { gameName }, cancellationToken);
        return meta?.LastCollectedAt;
    }

    public async Task<bool> HasFreshDataAsync(string gameName, CancellationToken cancellationToken = default) {
        var last = await GetLastCollectedAtAsync(gameName, cancellationToken);
        return last.HasValue && last.Value.Date == DateTime.UtcNow.Date;
    }

    public async Task SaveSummaryAsync(string gameName, GameSummary summary, CancellationToken cancellationToken = default) {
        var json = JsonSerializer.Serialize(summary);
        _db.CachedSummaries.Add(new CachedSummary {
            GameName = gameName,
            Json = json,
            GeneratedAt = summary.GeneratedAt
        });
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<GameSummary?> GetSummaryAsync(string gameName, CancellationToken cancellationToken = default) {
        var cached = await _db.CachedSummaries
            .Where(s => s.GameName == gameName)
            .OrderByDescending(s => s.GeneratedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (cached == null || string.IsNullOrWhiteSpace(cached.Json))
            return null;

        return JsonSerializer.Deserialize<GameSummary>(cached.Json);
    }

    public async Task<bool> HasFreshSummaryAsync(string gameName, CancellationToken cancellationToken = default) {
        var latest = await _db.CachedSummaries
            .Where(s => s.GameName == gameName)
            .OrderByDescending(s => s.GeneratedAt)
            .Select(s => (DateTime?)s.GeneratedAt)
            .FirstOrDefaultAsync(cancellationToken);

        return latest.HasValue && latest.Value.Date == DateTime.UtcNow.Date;
    }
}
