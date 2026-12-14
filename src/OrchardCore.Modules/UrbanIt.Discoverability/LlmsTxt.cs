using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Records;
using YesSql;
using YesSql.Services;

namespace UrbanIt.Discoverability;

/// <summary>
/// /llms.txt (https://llmstxt.org): a plain Markdown map of the site for AI assistants, built on each request from the
/// published pages and posts, their titles and meta descriptions. Only the title, summary, intro, headings and external
/// links come from <see cref="DiscoverabilitySettings"/>, so the list of pages never drifts from the site.
/// </summary>
internal static class LlmsTxt
{
    // Alphabetical in any language: accents are ignored, so "Όροι" sorts with "Ο", not after "Ω".
    private static readonly StringComparer _byTitle = StringComparer.Create(CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace);

    public static async Task WriteAsync(HttpContext context)
    {
        var services = context.RequestServices;
        var (site, settings) = await services.GetRequiredService<DiscoverabilitySettingsAccessor>().GetAsync();

        if (!settings.LlmsTxt)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var origin = SitePages.Origin(site) ?? $"{context.Request.Scheme}://{context.Request.Host}{context.Request.PathBase}";
        var types = SitePages.AllTypes(settings);

        var items = await services.GetRequiredService<YesSql.ISession>()
            .Query<ContentItem, ContentItemIndex>(x => x.Published && x.ContentType.IsIn(types))
            .ListAsync();

        var entries = items
            .Select(item => (Item: item, Url: SitePages.Url(item, site, origin)))
            .Where(x => x.Url != null)
            .ToList();

        var home = entries.FirstOrDefault(x => x.Url == origin + "/");
        var pinned = (settings.PinnedPaths ?? []).Select(p => origin + "/" + p.Trim('/')).ToList();
        var pages = entries
            .Where(x => SitePages.IsPage(settings, x.Item.ContentType) && x.Url != home.Url)
            .OrderBy(x => pinned.IndexOf(x.Url) is var i and >= 0 ? i : int.MaxValue)
            .ThenBy(x => x.Item.DisplayText, _byTitle)
            .ToList();
        var posts = entries
            .Where(x => SitePages.IsPost(settings, x.Item.ContentType))
            .OrderByDescending(x => SitePages.PostDate(x.Item))
            .ToList();

        var title = FirstNonEmpty(settings.LlmsTitle, site.SiteName, new Uri(origin).Host);
        var text = new StringBuilder();
        text.Append("# ").AppendLine(title).AppendLine();

        var summary = FirstNonEmpty(settings.LlmsSummary, home.Item != null ? SitePages.MetaDescription(home.Item) : null);
        if (summary != null)
        {
            text.Append("> ").AppendLine(summary).AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(settings.LlmsIntro))
        {
            text.AppendLine(settings.LlmsIntro.Replace("{origin}", origin).Trim()).AppendLine();
        }

        var cultures = settings.CultureHeadings ?? [];
        if (cultures.Count > 0)
        {
            foreach (var (culture, heading) in cultures)
            {
                AppendSection(text, heading, pages.Where(x => string.Equals(SitePages.Culture(x.Item), culture, StringComparison.OrdinalIgnoreCase)), date: false);
            }

            AppendSection(text, settings.PagesHeading, pages.Where(x => SitePages.Culture(x.Item) is not { } c || !cultures.ContainsKey(c)), date: false);
        }
        else
        {
            AppendSection(text, settings.PagesHeading, pages, date: false);
        }

        AppendSection(text, settings.PostsHeading, posts, date: true);

        if (settings.Elsewhere?.Count > 0)
        {
            text.Append("## ").AppendLine(settings.ElsewhereHeading).AppendLine();
            foreach (var link in settings.Elsewhere)
            {
                text.Append("- [").Append(link.Name).Append("](").Append(link.Url).AppendLine(")");
            }

            text.AppendLine();
        }

        text.AppendLine("## Optional").AppendLine();
        text.Append("- [Sitemap](").Append(origin).AppendLine("/sitemap.xml)");

        context.Response.ContentType = "text/plain; charset=utf-8";
        context.Response.Headers.CacheControl = "public, max-age=3600";
        await context.Response.WriteAsync(text.ToString());
    }

    private static void AppendSection(StringBuilder text, string heading, IEnumerable<(ContentItem Item, string Url)> entries, bool date)
    {
        var list = entries.ToList();
        if (list.Count == 0)
        {
            return;
        }

        text.Append("## ").AppendLine(heading).AppendLine();
        foreach (var (item, url) in list)
        {
            AppendLink(text, item, url, date);
        }

        text.AppendLine();
    }

    private static void AppendLink(StringBuilder text, ContentItem item, string url, bool date)
    {
        text.Append("- [").Append(item.DisplayText).Append("](").Append(url).Append(')');

        var published = SitePages.PostDate(item);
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

    private static string FirstNonEmpty(params string[] values) => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();
}
