using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.Reddit.Models;

internal class ArcticShiftCommentResponse
{
    [JsonPropertyName("data")]
    public List<ArcticShiftComment>? Data { get; set; }
}
