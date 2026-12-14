using GameNewsAggregator.Models;
using GameNewsAggregator.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace GameNewsAggregator.Tests;

public class OfficialAndReviewTests
{
    private readonly RepostFilterService _filter = new(NullLogger<RepostFilterService>.Instance);

    [Fact]
    public void ExcludesOfficialPost_KeepsIndependentReviewOfSameEvent()
    {
        var config = new GameSearchConfig
        {
            Name = "Butcher Hero",
            OfficialSources = [new OfficialSource { Type = "YouTube", Identifier = "Multicast Games" }]
        };

        var items = new List<ContentItem>
        {
            new()
            {
                Title = "Butcher Hero patch 1.4 is live",
                Author = "Multicast Games",
                ContentSnippet = "Today we shipped patch 1.4 with boss balance and new codes."
            },
            new()
            {
                Title = "Patch 1.4 broke the tower",
                Author = "IndieReviewer",
                ContentSnippet = "I tried the new patch. Bosses are easier, but the tower reward is worse than before."
            },
            new()
            {
                Title = "Butcher Hero patch 1.4 is live",
                Author = "Reposter",
                ContentSnippet = "Today we shipped patch 1.4 with boss balance and new codes."
            }
        };

        var result = _filter.FilterReposts(items, config);

        Assert.Single(result);
        Assert.Equal("IndieReviewer", result[0].Author);
        Assert.DoesNotContain(result, i => i.Author == "Multicast Games");
        Assert.DoesNotContain(result, i => i.Author == "Reposter");
    }
}
