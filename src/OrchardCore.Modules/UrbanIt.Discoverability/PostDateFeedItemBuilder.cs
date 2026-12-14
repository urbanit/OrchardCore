using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentManagement;
using OrchardCore.Feeds;
using OrchardCore.Feeds.Models;

namespace UrbanIt.Discoverability;

/// <summary>
/// A post's date on this site is its Created date (editors set it in the admin); Published only records when it
/// first went live. Orchard's RSS builder writes Published as pubDate, so this rewrites it to Created, the same date
/// the structured data and /llms.txt use.
/// The feed controller resolves a single IFeedItemBuilder (the last registered), so this one wraps the others:
/// it runs every other registered builder first, then fixes the dates once their contextualizers have run.
/// </summary>
public sealed class PostDateFeedItemBuilder : IFeedItemBuilder
{
    private readonly IServiceProvider _services;

    public PostDateFeedItemBuilder(IServiceProvider services)
    {
        _services = services;
    }

    public async Task PopulateAsync(FeedContext context)
    {
        foreach (var builder in _services.GetServices<IFeedItemBuilder>())
        {
            if (builder is not PostDateFeedItemBuilder)
            {
                await builder.PopulateAsync(context);
            }
        }

        if (context.Format != "rss")
        {
            return;
        }

        foreach (var feedItem in context.Response.Items.OfType<FeedItem<ContentItem>>())
        {
            var date = SitePages.PostDate(feedItem.Item);

            if (date.HasValue)
            {
                context.Response.Contextualize(_ => feedItem.Element.SetElementValue("pubDate", date.Value.ToString("r")));
            }
        }
    }
}
