using GameNewsAggregator.Models;
using GameNewsAggregator.Services;
using Xunit;

namespace GameNewsAggregator.Tests;

public class TopicMergeServiceTests
{
    private readonly TopicMergeService _service = new();

    [Fact]
    public void MergeSimilar_CombinesSameTitle()
    {
        var topics = new List<TopicCard>
        {
            new()
            {
                Title = "Promo codes for Butcher Hero",
                Summary = "Коды не работают",
                Links = [new SourceLink { Source = "YouTube", Url = "https://yt/1" }]
            },
            new()
            {
                Title = "Promo codes for Butcher Hero",
                Summary = "Список промокодов",
                Links = [new SourceLink { Source = "GoogleNews", Url = "https://news/1" }]
            }
        };

        var result = _service.MergeSimilar(topics);

        Assert.Single(result);
        Assert.Equal(2, result[0].Links.Count);
    }

    [Fact]
    public void MergeSimilar_KeepsDifferentTopics()
    {
        var topics = new List<TopicCard>
        {
            new() { Title = "Boss strategy stage 49", Summary = "A" },
            new() { Title = "Hidden chest island 6", Summary = "B" }
        };

        var result = _service.MergeSimilar(topics);

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void MergeSimilar_MergesSimilarTitles()
    {
        var topics = new List<TopicCard>
        {
            new()
            {
                Title = "BC Boss Kick 003 Gameplay",
                Summary = "Бой с боссом",
                Links = [new SourceLink { Url = "https://yt/a" }]
            },
            new()
            {
                Title = "BC_Boss_Kick_003 Gameplay",
                Summary = "Короткое видео боя",
                Links = [new SourceLink { Url = "https://yt/b" }]
            }
        };

        var result = _service.MergeSimilar(topics);

        Assert.Single(result);
        Assert.Equal(2, result[0].Links.Count);
    }

    [Fact]
    public void MergeSimilar_DeduplicatesFacts()
    {
        var topics = new List<TopicCard>
        {
            new()
            {
                Title = "Unlimited gems mod",
                ConfirmedFacts = ["Мод даёт гемы"]
            },
            new()
            {
                Title = "Unlimited gems mod tutorial",
                ConfirmedFacts = ["Мод даёт гемы", "Работает на Android"]
            }
        };

        var result = _service.MergeSimilar(topics);

        Assert.Single(result);
        Assert.Equal(2, result[0].ConfirmedFacts.Count);
    }

    [Fact]
    public void MergeSimilar_ClearsTitleOnlyIfAnyHasText()
    {
        var topics = new List<TopicCard>
        {
            new() { Title = "Secret chest island", TitleOnly = true, Summary = "Только заголовок" },
            new() { Title = "Secret chest island", TitleOnly = false, Summary = "Сундук на острове 6" }
        };

        var result = _service.MergeSimilar(topics);

        Assert.Single(result);
        Assert.False(result[0].TitleOnly);
        Assert.Contains("Сундук", result[0].Summary);
    }
}
