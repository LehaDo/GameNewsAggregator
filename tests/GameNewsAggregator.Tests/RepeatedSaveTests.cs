using GameNewsAggregator.Models;
using GameNewsAggregator.Services;
using GameNewsAggregator.Storage;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GameNewsAggregator.Tests;

public class RepeatedSaveTests
{
    [Fact]
    public async Task SecondRun_DoesNotDuplicateSameItems()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var repo = new EfContentRepository(db);
        var dedup = new DeduplicationService();

        var batch = new List<ContentItem>
        {
            new()
            {
                Source = "YouTube",
                ExternalId = "vid-1",
                Url = "https://www.youtube.com/watch?v=vid-1",
                Title = "Boss guide",
                ContentSnippet = "How to kite the dragon",
                GameName = "Butcher Hero"
            },
            new()
            {
                Source = "Reddit",
                ExternalId = "post-1",
                Url = "https://www.reddit.com/comments/post-1",
                Title = "Promo codes",
                ContentSnippet = "Code HERO2026 still works",
                GameName = "Butcher Hero"
            }
        };

        var first = dedup.Deduplicate(batch);
        await repo.SaveAsync("Butcher Hero", first);

        var second = dedup.Deduplicate(batch.Select(Clone).ToList());
        await repo.SaveAsync("Butcher Hero", second);

        var stored = await repo.GetByGameAsync("Butcher Hero");
        Assert.Equal(2, stored.Count);
        Assert.Equal(2, stored.Select(i => i.ExternalId).Distinct().Count());
    }

    private static ContentItem Clone(ContentItem item) => new()
    {
        Source = item.Source,
        ExternalId = item.ExternalId,
        Url = item.Url,
        Title = item.Title,
        ContentSnippet = item.ContentSnippet,
        GameName = item.GameName
    };
}
