using System.Text.Json.Nodes;
using OrchardCore.ContentManagement;
using OrchardCore.Settings;

namespace UrbanIt.Discoverability;

/// <summary>
/// The public pages of the site (the content types in <see cref="DiscoverabilitySettings"/>), and how to build their absolute URLs.
/// </summary>
public static class SitePages
{
    public static bool IsPage(DiscoverabilitySettings settings, string contentType) => settings.PageTypes?.Contains(contentType) == true;

    public static bool IsPost(DiscoverabilitySettings settings, string contentType) => settings.PostTypes?.Contains(contentType) == true;

    public static bool IsPublicType(DiscoverabilitySettings settings, string contentType) => IsPage(settings, contentType) || IsPost(settings, contentType);

    public static string[] AllTypes(DiscoverabilitySettings settings) => [.. settings.PageTypes ?? [], .. settings.PostTypes ?? []];

    /// <summary>The site's origin, from Settings > General > Base URL, without a trailing slash; null if not set.</summary>
    public static string Origin(ISite site) => string.IsNullOrWhiteSpace(site.BaseUrl) ? null : site.BaseUrl.TrimEnd('/');

    /// <summary>The item's absolute URL ("/" for the home page), or null when it has no address.</summary>
    public static string Url(ContentItem item, ISite site, string origin)
    {
        if (origin == null)
        {
            return null;
        }

        if (IsHome(item, site))
        {
            return origin + "/";
        }

        JsonObject content = item.Content;
        var path = content?["AutoroutePart"]?["Path"]?.GetValue<string>();

        return string.IsNullOrWhiteSpace(path) ? null : $"{origin}/{path.TrimStart('/')}";
    }

    public static bool IsHome(ContentItem item, ISite site)
        => site.HomeRoute != null
            && site.HomeRoute.TryGetValue("contentItemId", out var homeId)
            && string.Equals(homeId?.ToString(), item.ContentItemId, StringComparison.Ordinal);

    /// <summary>The post's date as shown to readers: Created (set by the editor), falling back to Published.</summary>
    public static DateTime? PostDate(ContentItem item) => item.CreatedUtc ?? item.PublishedUtc;

    public static string MetaDescription(ContentItem item) => Text(item, "SeoMetaPart", "MetaDescription");

    /// <summary>The item's culture from its LocalizationPart, or null.</summary>
    public static string Culture(ContentItem item) => Text(item, "LocalizationPart", "Culture");

    /// <summary>The item's translation set from its LocalizationPart, or null.</summary>
    public static string LocalizationSet(ContentItem item) => Text(item, "LocalizationPart", "LocalizationSet");

    private static string Text(ContentItem item, string part, string field)
    {
        JsonObject content = item.Content;
        var node = content?[part]?[field];
        var value = node is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
