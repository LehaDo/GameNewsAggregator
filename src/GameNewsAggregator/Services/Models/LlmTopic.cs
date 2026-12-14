using System.Text.Json.Serialization;

namespace GameNewsAggregator.Services.Models;

internal class LlmTopic
{
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("summary")]
    public string? Summary { get; set; }

    [JsonPropertyName("confirmedFacts")]
    public List<string>? ConfirmedFacts { get; set; }

    [JsonPropertyName("opinionsAndBugs")]
    public List<string>? OpinionsAndBugs { get; set; }

    [JsonPropertyName("links")]
    public List<LlmLink>? Links { get; set; }

    [JsonPropertyName("titleOnly")]
    public bool TitleOnly { get; set; }

    [JsonPropertyName("commentsSummary")]
    public string? CommentsSummary { get; set; }

    [JsonPropertyName("publishedAt")]
    public DateTime? PublishedAt { get; set; }
}
