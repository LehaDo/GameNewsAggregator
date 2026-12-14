using GameNewsAggregator.Models;
using GameNewsAggregator.Services;
using Xunit;

namespace GameNewsAggregator.Tests;

public class DeduplicationServiceTests
{
    private readonly DeduplicationService _service = new();

    [Fact]
    public void Deduplicate_RemovesIdenticalItems()
    {
        var items = new List<ContentItem>
        {
            new() { Url = "https://example.com/1", Title = "Same", ContentSnippet = "Text" },
            new() { Url = "https://example.com/1", Title = "Same", ContentSnippet = "Text" },
            new() { Url = "https://example.com/2", Title = "Different", ContentSnippet = "Other" }
        };

        var result = _service.Deduplicate(items);

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void Deduplicate_KeepsDifferentContent()
    {
        var items = new List<ContentItem>
        {
            new() { Url = "https://a.com", Title = "A", ContentSnippet = "One" },
            new() { Url = "https://b.com", Title = "B", ContentSnippet = "Two" }
        };

        var result = _service.Deduplicate(items);

        Assert.Equal(2, result.Count);
    }
}
