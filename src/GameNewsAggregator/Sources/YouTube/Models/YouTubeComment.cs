using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.YouTube.Models;

internal class YouTubeComment
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("snippet")]
    public YouTubeCommentSnippet? Snippet { get; set; }
}
