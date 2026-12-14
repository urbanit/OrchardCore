using System.Text.Json.Nodes;
using OrchardCore.ContentManagement;
using OrchardCore.Settings;

namespace UrbanIt.Theme;

/// <summary>
/// The public pages of the site: the same content types as /sitemap.xml, and how to build their absolute URLs.
/// </summary>
internal static class SitePages
{
    public static readonly string[] PageTypes = ["MarkDownPage", "FlowPage", "LiquidPage", "Blog"];
    public const string PostType = "BlogPost";
    public static readonly string[] AllTypes = [.. PageTypes, PostType];

    public static bool IsPublicType(string contentType) => AllTypes.Contains(contentType);

    /// <summary>The site's origin, from Settings > General > Base URL, without a trailing slash; null if not set.</summary>
    public static string Origin(ISite site) => string.IsNullOrWhiteSpace(site.BaseUrl) ? null : site.BaseUrl.TrimEnd('/');

    /// <summary>The item's absolute URL ("/" for the home page), or null when it has no address.</summary>
    public static string Url(ContentItem item, ISite site, string origin)
    {
        if (origin == null)
        {
            return null;
        }

        if (site.HomeRoute != null
            && site.HomeRoute.TryGetValue("contentItemId", out var homeId)
            && string.Equals(homeId?.ToString(), item.ContentItemId, StringComparison.Ordinal))
        {
            return origin + "/";
        }

        JsonObject content = item.Content;
        var path = content?["AutoroutePart"]?["Path"]?.GetValue<string>();

        return string.IsNullOrWhiteSpace(path) ? null : $"{origin}/{path.TrimStart('/')}";
    }

    /// <summary>The post's date as shown to readers: Created (set by the editor), falling back to Published.</summary>
    public static DateTime? PostDate(ContentItem item) => item.CreatedUtc ?? item.PublishedUtc;

    public static string MetaDescription(ContentItem item)
    {
        JsonObject content = item.Content;
        var value = content?["SeoMetaPart"]?["MetaDescription"]?.GetValue<string>();

        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
