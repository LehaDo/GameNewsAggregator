using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.X.Models;

internal class XSearchResponse
{
    [JsonPropertyName("data")]
    public List<XTweet>? Data { get; set; }

    [JsonPropertyName("includes")]
    public XIncludes? Includes { get; set; }
}
