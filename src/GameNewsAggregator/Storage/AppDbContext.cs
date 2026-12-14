using GameNewsAggregator.Models;
using Microsoft.EntityFrameworkCore;

namespace GameNewsAggregator.Storage;

/// <summary>
/// Контекст базы данных для хранения собранного контента и выжимок.
/// </summary>
public class AppDbContext : DbContext {
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<ContentItem> ContentItems => Set<ContentItem>();
    public DbSet<CollectionMetadata> CollectionMetadata => Set<CollectionMetadata>();
    public DbSet<CachedSummary> CachedSummaries => Set<CachedSummary>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        modelBuilder.Entity<ContentItem>(entity => {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.GameName);
            entity.HasIndex(e => new { e.Source, e.ExternalId }).IsUnique();
            entity.Property(e => e.Title).HasMaxLength(1000);
            entity.Property(e => e.Url).HasMaxLength(2000);
        });

        modelBuilder.Entity<CollectionMetadata>(entity => {
            entity.HasKey(e => e.GameName);
        });

        modelBuilder.Entity<CachedSummary>(entity => {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.GameName);
            entity.Property(e => e.Json).HasColumnType("TEXT");
        });
    }
}
