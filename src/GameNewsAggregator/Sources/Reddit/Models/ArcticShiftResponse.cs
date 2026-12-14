using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.Reddit.Models;

internal class ArcticShiftResponse
{
    [JsonPropertyName("data")]
    public List<ArcticShiftPost>? Data { get; set; }
}
