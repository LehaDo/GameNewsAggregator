using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.YouTube.Models;

internal class YouTubeCommentThreadSnippet
{
    [JsonPropertyName("topLevelComment")]
    public YouTubeComment? TopLevelComment { get; set; }
}
