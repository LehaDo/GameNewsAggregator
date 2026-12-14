using System.Text.Json.Serialization;

namespace GameNewsAggregator.Services.Models;

internal class LlmLink
{
    [JsonPropertyName("source")]
    public string? Source { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("label")]
    public string? Label { get; set; }
}
