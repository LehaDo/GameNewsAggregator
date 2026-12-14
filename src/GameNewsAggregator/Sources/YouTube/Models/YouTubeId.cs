using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.YouTube.Models;

internal class YouTubeId
{
    [JsonPropertyName("videoId")]
    public string? VideoId { get; set; }
}
