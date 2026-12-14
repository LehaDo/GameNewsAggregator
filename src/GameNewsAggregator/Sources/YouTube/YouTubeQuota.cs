using System.Net;

namespace GameNewsAggregator.Sources.YouTube;

/// <summary>
/// Определяет, что квота YouTube Data API исчерпана.
/// </summary>
public static class YouTubeQuota {
    public static bool IsExhausted(HttpStatusCode status, string? body) {
        if (status != HttpStatusCode.Forbidden && (int)status != 429)
            return false;

        if (string.IsNullOrWhiteSpace(body))
            return status == HttpStatusCode.Forbidden;

        return body.Contains("quotaExceeded", StringComparison.OrdinalIgnoreCase)
            || body.Contains("dailyLimitExceeded", StringComparison.OrdinalIgnoreCase)
            || body.Contains("rateLimitExceeded", StringComparison.OrdinalIgnoreCase);
    }
}
