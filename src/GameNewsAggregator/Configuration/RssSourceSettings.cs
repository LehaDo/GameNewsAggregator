namespace GameNewsAggregator.Configuration;

/// <summary>
/// Настройки RSS-источника.
/// </summary>
public class RssSourceSettings : SourceSettings
{
    /// <summary>Список URL RSS/Atom-лент.</summary>
    public List<string> Feeds { get; set; } = new();
}
