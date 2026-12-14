namespace GameNewsAggregator.Configuration;

/// <summary>
/// Базовые настройки источника.
/// </summary>
public class SourceSettings
{
    /// <summary>Включён ли источник.</summary>
    public bool Enabled { get; set; }

    /// <summary>API-ключ (если требуется).</summary>
    public string? ApiKey { get; set; }
}
