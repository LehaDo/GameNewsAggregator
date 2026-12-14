using System.Text.Json.Serialization;

namespace GameNewsAggregator.Services.Models;

internal class LlmResponse
{
    [JsonPropertyName("overallSummary")]
    public string? OverallSummary { get; set; }

    [JsonPropertyName("topics")]
    public List<LlmTopic>? Topics { get; set; }
}
