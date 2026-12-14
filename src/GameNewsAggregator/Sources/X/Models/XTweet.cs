using System.Text.Json.Serialization;

namespace GameNewsAggregator.Sources.X.Models;

internal class XTweet
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("text")]
    public string? Text { get; set; }

    [JsonPropertyName("author_id")]
    public string? AuthorId { get; set; }

    [JsonPropertyName("created_at")]
    public DateTime? CreatedAt { get; set; }

    [JsonPropertyName("conversation_id")]
    public string? ConversationId { get; set; }
}
