using System.Net;
using GameNewsAggregator.Sources.YouTube;
using Xunit;

namespace GameNewsAggregator.Tests;

public class YouTubeQuotaTests
{
    [Fact]
    public void IsExhausted_TrueOnQuotaExceeded()
    {
        var body = """{"error":{"errors":[{"reason":"quotaExceeded","message":"The request cannot be completed because you have exceeded your quota."}]}}""";

        Assert.True(YouTubeQuota.IsExhausted(HttpStatusCode.Forbidden, body));
    }

    [Fact]
    public void IsExhausted_TrueOnDailyLimit()
    {
        Assert.True(YouTubeQuota.IsExhausted(HttpStatusCode.Forbidden, "dailyLimitExceeded"));
    }

    [Fact]
    public void IsExhausted_FalseOnOtherForbidden()
    {
        Assert.False(YouTubeQuota.IsExhausted(HttpStatusCode.Forbidden, "commentsDisabled"));
    }

    [Fact]
    public void IsExhausted_FalseOnSuccess()
    {
        Assert.False(YouTubeQuota.IsExhausted(HttpStatusCode.OK, "{}"));
    }
}
