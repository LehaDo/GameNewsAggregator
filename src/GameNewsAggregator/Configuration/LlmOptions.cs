namespace GameNewsAggregator.Configuration;

/// <summary>
/// Настройки LLM для генерации выжимок.
/// </summary>
public class LlmOptions
{
    /// <summary>Базовый URL API (OpenAI-совместимый).</summary>
    public string BaseUrl { get; set; } = "https://api.openai.com/v1";

    /// <summary>API-ключ.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Модель.</summary>
    public string Model { get; set; } = "gpt-4o-mini";

    /// <summary>Максимальное количество токенов в ответе.</summary>
    public int MaxTokens { get; set; } = 2000;
}
