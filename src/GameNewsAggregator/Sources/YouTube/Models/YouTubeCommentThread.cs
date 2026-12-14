using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.YouTube.Models;

internal class YouTubeCommentThread
{
    [JsonPropertyName("snippet")]
    public YouTubeCommentThreadSnippet? Snippet { get; set; }
}
