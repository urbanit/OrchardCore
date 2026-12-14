using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.Environment.Shell.Scope;

namespace UrbanIt.Discoverability;

/// <summary>
/// Tells IndexNow (Bing, Yandex, Seznam, Naver...) when a public page or post is published, unpublished or deleted,
/// so search engines recrawl it without waiting for the sitemap. All changes in one request go out as a single
/// submission, after the request has finished. Only hosts in <see cref="IndexNowOptions.Hosts"/> submit, so staging and local never do.
/// </summary>
public sealed class IndexNowContentHandler : ContentHandlerBase
{
    internal const string HttpClientName = "UrbanIt.IndexNow";

    private readonly DiscoverabilitySettingsAccessor _settings;
    private readonly IndexNowOptions _options;
    private readonly ILogger _logger;
    private readonly HashSet<string> _urls = new(StringComparer.Ordinal);
    private string _host;
    private string _origin;

    public IndexNowContentHandler(DiscoverabilitySettingsAccessor settings, IOptions<IndexNowOptions> options, ILogger<IndexNowContentHandler> logger)
    {
        _settings = settings;
        _options = options.Value;
        _logger = logger;
    }

    public override Task PublishedAsync(PublishContentContext context) => QueueAsync(context.ContentItem);

    public override Task UnpublishedAsync(PublishContentContext context) => QueueAsync(context.ContentItem);

    public override Task RemovedAsync(RemoveContentContext context) => context.NoActiveVersionLeft ? QueueAsync(context.ContentItem) : Task.CompletedTask;

    private async Task QueueAsync(ContentItem item)
    {
        if (item == null)
        {
            return;
        }

        var (site, settings) = await _settings.GetAsync();

        if (!SitePages.IsPublicType(settings, item.ContentType))
        {
            return;
        }

        var origin = SitePages.Origin(site);
        var url = SitePages.Url(item, site, origin);

        if (url == null)
        {
            return;
        }

        var host = new Uri(origin).Host;

        if (string.IsNullOrWhiteSpace(_options.Key) || _options.Hosts?.Contains(host, StringComparer.OrdinalIgnoreCase) != true)
        {
            _logger.LogDebug("IndexNow: not submitting {Url}, host {Host} is not in the IndexNow host list.", url, host);
            return;
        }

        var first = _urls.Count == 0;
        _urls.Add(url);
        _host = host;
        _origin = origin;

        if (first)
        {
            ShellScope.AddDeferredTask(scope => SubmitAsync(scope.ServiceProvider));
        }
    }

    private async Task SubmitAsync(IServiceProvider services)
    {
        var urls = _urls.ToArray();

        try
        {
            var client = services.GetRequiredService<IHttpClientFactory>().CreateClient(HttpClientName);
            var body = new
            {
                host = _host,
                key = _options.Key,
                keyLocation = $"{_origin}/{_options.Key}.txt",
                urlList = urls,
            };

            using var response = await client.PostAsJsonAsync(_options.Endpoint, body);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("IndexNow: submitted {Count} URL(s), status {Status}: {Urls}", urls.Length, (int)response.StatusCode, string.Join(", ", urls));
            }
            else
            {
                _logger.LogWarning("IndexNow: submission of {Count} URL(s) failed with status {Status}: {Urls}", urls.Length, (int)response.StatusCode, string.Join(", ", urls));
            }
        }
        catch (Exception ex)
        {
            // Never let a search-engine ping break publishing.
            _logger.LogWarning(ex, "IndexNow: submission of {Count} URL(s) failed.", urls.Length);
        }
    }
}
