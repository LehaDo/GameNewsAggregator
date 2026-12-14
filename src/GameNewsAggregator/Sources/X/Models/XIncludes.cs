using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.X.Models;

internal class XIncludes
{
    [JsonPropertyName("users")]
    public List<XUser>? Users { get; set; }
}
