using GameNewsAggregator.Models;
using GameNewsAggregator.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace GameNewsAggregator.Tests;

public class RepostFilterServiceTests
{
    private readonly RepostFilterService _filter = new(NullLogger<RepostFilterService>.Instance);

    [Fact]
    public void FilterReposts_RemovesOfficialContent()
    {
        var config = new GameSearchConfig
        {
            Name = "TestGame",
            OfficialSources = new List<OfficialSource>
            {
                new() { Type = "YouTube", Identifier = "OfficialChannel" }
            }
        };

        var items = new List<ContentItem>
        {
            new() { Title = "Official Announcement", Author = "OfficialChannel", ContentSnippet = "Big news" },
            new() { Title = "My Review", Author = "FanUser", ContentSnippet = "I think this game is great" }
        };

        var result = _filter.FilterReposts(items, config);

        Assert.Single(result);
        Assert.Equal("My Review", result[0].Title);
    }

    [Fact]
    public void FilterReposts_RemovesPureRepost()
    {
        var config = new GameSearchConfig
        {
            Name = "TestGame",
            OfficialSources = new List<OfficialSource>
            {
                new() { Type = "Domain", Identifier = "official.com" }
            }
        };

        var items = new List<ContentItem>
        {
            new() { Title = "Patch Notes 1.2", Url = "https://official.com/patch", ContentSnippet = "Fixed bugs and added content" },
            new() { Title = "Patch Notes 1.2", Author = "Reposter", ContentSnippet = "Fixed bugs and added content" },
            new() { Title = "My thoughts on the patch", Author = "Reviewer", ContentSnippet = "The new content is interesting but needs balance" }
        };

        var result = _filter.FilterReposts(items, config);

        Assert.Single(result);
        Assert.Contains("thoughts", result[0].Title);
    }

    [Fact]
    public void FilterReposts_KeepsAllWhenNoOfficialSources()
    {
        var config = new GameSearchConfig { Name = "TestGame" };
        var items = new List<ContentItem>
        {
            new() { Title = "Post 1" },
            new() { Title = "Post 2" }
        };

        var result = _filter.FilterReposts(items, config);

        Assert.Equal(2, result.Count);
    }
}
