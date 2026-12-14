using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.YouTube.Models;

internal class YouTubeCommentResponse
{
    [JsonPropertyName("items")]
    public List<YouTubeCommentThread>? Items { get; set; }
}
