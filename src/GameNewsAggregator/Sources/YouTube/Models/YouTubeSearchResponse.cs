using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.YouTube.Models;

internal class YouTubeSearchResponse
{
    [JsonPropertyName("items")]
    public List<YouTubeSearchItem>? Items { get; set; }
}
