using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.X.Models;

internal class XUser
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("username")]
    public string? Username { get; set; }
}
