using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.Reddit.Models;

internal class ArcticShiftComment
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("body")]
    public string? Body { get; set; }

    [JsonPropertyName("author")]
    public string? Author { get; set; }

    [JsonPropertyName("created_utc")]
    [JsonConverter(typeof(FlexibleLongConverter))]
    public long? CreatedUtc { get; set; }

    [JsonPropertyName("link_id")]
    public string? LinkId { get; set; }
}
