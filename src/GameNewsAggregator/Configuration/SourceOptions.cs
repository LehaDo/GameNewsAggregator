namespace GameNewsAggregator.Configuration;

/// <summary>
/// Настройки всех источников данных.
/// </summary>
public class SourceOptions
{
    /// <summary>Настройки YouTube.</summary>
    public SourceSettings YouTube { get; set; } = new();

    /// <summary>Настройки Reddit.</summary>
    public RedditSourceSettings Reddit { get; set; } = new();

    /// <summary>Настройки RSS-лент и блогов.</summary>
    public RssSourceSettings RssBlogs { get; set; } = new();

    /// <summary>Настройки X (Twitter).</summary>
    public SourceSettings X { get; set; } = new();

    /// <summary>Настройки Google News.</summary>
    public SourceSettings GoogleNews { get; set; } = new();
}
