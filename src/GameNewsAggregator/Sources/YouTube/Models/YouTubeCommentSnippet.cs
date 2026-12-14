using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.YouTube.Models;

internal class YouTubeCommentSnippet
{
    [JsonPropertyName("textDisplay")]
    public string? TextDisplay { get; set; }

    [JsonPropertyName("authorDisplayName")]
    public string? AuthorDisplayName { get; set; }

    [JsonPropertyName("publishedAt")]
    public DateTime? PublishedAt { get; set; }
}
