namespace GameNewsAggregator.Configuration;

/// <summary>
/// Настройки Reddit-источника.
/// </summary>
public class RedditSourceSettings : SourceSettings
{
    /// <summary>Список сабреддитов для поиска (без префикса r/).</summary>
    public List<string> Subreddits { get; set; } = new();
}
