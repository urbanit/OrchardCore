using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Settings;
using YesSql;
using YesSql.Services;

namespace UrbanIt.Theme;

/// <summary>
/// /llms.txt (https://llmstxt.org): a plain Markdown map of the site for AI assistants, built on each request from the
/// published pages and posts, their titles and meta descriptions. Nothing here is written by hand, so it never drifts.
/// </summary>
internal static class LlmsTxt
{
    private static readonly string[] _elsewhere =
    [
        "- [LinkedIn](https://www.linkedin.com/in/urbanit/)",
        "- [GitHub](https://github.com/urbanit/)",
    ];

    public static async Task WriteAsync(HttpContext context)
    {
        var services = context.RequestServices;
        var site = await services.GetRequiredService<ISiteService>().GetSiteSettingsAsync();
        var origin = SitePages.Origin(site) ?? $"{context.Request.Scheme}://{context.Request.Host}{context.Request.PathBase}";

        var items = await services.GetRequiredService<YesSql.ISession>()
            .Query<ContentItem, ContentItemIndex>(x => x.Published && x.ContentType.IsIn(SitePages.AllTypes))
            .ListAsync();

        var entries = items
            .Select(item => (Item: item, Url: SitePages.Url(item, site, origin)))
            .Where(x => x.Url != null)
            .ToList();

        var home = entries.FirstOrDefault(x => x.Url == origin + "/");
        var pages = entries
            .Where(x => x.Item.ContentType != SitePages.PostType && x.Url != home.Url)
            .OrderBy(x => x.Url.EndsWith("/whoami", StringComparison.Ordinal) ? 0 : 1)
            .ThenBy(x => x.Item.DisplayText, StringComparer.OrdinalIgnoreCase);
        var posts = entries
            .Where(x => x.Item.ContentType == SitePages.PostType)
            .OrderByDescending(x => x.Item.PublishedUtc ?? x.Item.CreatedUtc);

        var text = new StringBuilder();
        text.Append("# ").AppendLine(string.IsNullOrWhiteSpace(site.SiteName) ? "urbanit" : site.SiteName).AppendLine();

        var summary = home.Item != null ? SitePages.MetaDescription(home.Item) : null;
        if (summary != null)
        {
            text.Append("> ").AppendLine(summary).AppendLine();
        }

        text.Append("The website of Sotirios Roussos. Home: ").Append(origin).AppendLine("/").AppendLine();

        text.AppendLine("## Pages").AppendLine();
        foreach (var (item, url) in pages)
        {
            AppendLink(text, item, url, date: false);
        }

        text.AppendLine().AppendLine("## Articles").AppendLine();
        foreach (var (item, url) in posts)
        {
            AppendLink(text, item, url, date: true);
        }

        text.AppendLine().AppendLine("## Elsewhere").AppendLine();
        foreach (var line in _elsewhere)
        {
            text.AppendLine(line);
        }

        text.AppendLine().AppendLine("## Optional").AppendLine();
        text.Append("- [Sitemap](").Append(origin).AppendLine("/sitemap.xml)");

        context.Response.ContentType = "text/plain; charset=utf-8";
        context.Response.Headers.CacheControl = "public, max-age=3600";
        await context.Response.WriteAsync(text.ToString());
    }

    private static void AppendLink(StringBuilder text, ContentItem item, string url, bool date)
    {
        text.Append("- [").Append(item.DisplayText).Append("](").Append(url).Append(')');

        var published = item.PublishedUtc ?? item.CreatedUtc;
        if (date && published.HasValue)
        {
            text.Append(" (").Append(published.Value.ToString("yyyy-MM-dd")).Append(')');
        }

        var description = SitePages.MetaDescription(item);
        if (description != null)
        {
            text.Append(": ").Append(description);
        }

        text.AppendLine();
    }
}
