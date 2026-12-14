namespace GameNewsAggregator.Sources;

using GameNewsAggregator.Configuration;
using GameNewsAggregator.Models;
using Microsoft.Extensions.Options;

public abstract class SourceAdapterBase : ISourceAdapter
{
    protected readonly IOptionsMonitor<SourceOptions> Options;
    protected readonly IHttpClientFactory HttpClientFactory;
    protected readonly ILogger Logger;

    protected SourceAdapterBase(
        IOptionsMonitor<SourceOptions> options,
        IHttpClientFactory httpClientFactory,
        ILogger logger)
    {
        Options = options;
        HttpClientFactory = httpClientFactory;
        Logger = logger;
    }

    public abstract string Name { get; }
    public abstract bool IsEnabled { get; }

    /// <inheritdoc />
    public abstract Task<IReadOnlyList<ContentItem>> CollectAsync(string gameName, CancellationToken cancellationToken = default);

    protected HttpClient CreateHttpClient()
    {
        return HttpClientFactory.CreateClient("Default");
    }
}
