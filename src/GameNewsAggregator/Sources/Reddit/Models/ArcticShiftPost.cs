using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.Reddit.Models;

internal class ArcticShiftPost
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("selftext")]
    public string? Selftext { get; set; }

    [JsonPropertyName("author")]
    public string? Author { get; set; }

    [JsonPropertyName("created_utc")]
    [JsonConverter(typeof(FlexibleLongConverter))]
    public long? CreatedUtc { get; set; }
}
