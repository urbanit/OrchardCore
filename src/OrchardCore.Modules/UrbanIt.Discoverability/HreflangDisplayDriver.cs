using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentLocalization;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;
using OrchardCore.ResourceManagement;

namespace UrbanIt.Discoverability;

/// <summary>
/// On the page of a translated content item, links every published translation with
/// &lt;link rel="alternate" hreflang&gt; (and x-default to the default culture), so search engines treat them as one
/// page in several languages instead of unrelated pages.
/// </summary>
public sealed class HreflangDisplayDriver : ContentDisplayDriver
{
    private readonly DiscoverabilitySettingsAccessor _settings;
    private readonly IServiceProvider _services;
    private readonly IResourceManager _resourceManager;
    private bool _primaryContentRendered;

    public HreflangDisplayDriver(
        DiscoverabilitySettingsAccessor settings,
        IServiceProvider services,
        IResourceManager resourceManager)
    {
        _settings = settings;
        _services = services;
        _resourceManager = resourceManager;
    }

    public override async Task<IDisplayResult> DisplayAsync(ContentItem contentItem, BuildDisplayContext context)
    {
        // Only the page's own content item: the first one displayed, in Detail, and not a widget.
        if (_primaryContentRendered)
        {
            return null;
        }

        _primaryContentRendered = true;

        if (context.DisplayType != "Detail" || context.Shape.TryGetProperty(nameof(ContentTypeSettings.Stereotype), out string _))
        {
            return null;
        }

        var set = SitePages.LocalizationSet(contentItem);
        if (string.IsNullOrEmpty(set))
        {
            return null;
        }

        var (site, settings) = await _settings.GetAsync();
        var origin = SitePages.Origin(site);
        if (!settings.Hreflang || origin == null)
        {
            return null;
        }

        // Content Localization may not be enabled on this tenant: then there is nothing to link.
        var localizationManager = _services.GetService<IContentLocalizationManager>();
        if (localizationManager == null)
        {
            return null;
        }

        var versions = (await localizationManager.GetItemsForSetAsync(set))
            .Where(item => item.Published)
            .Select(item => (Culture: SitePages.Culture(item), Url: SitePages.Url(item, site, origin)))
            .Where(x => x.Culture != null && x.Url != null)
            .GroupBy(x => x.Culture, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();

        if (versions.Count < 2)
        {
            return null;
        }

        foreach (var (culture, url) in versions)
        {
            _resourceManager.RegisterLink(new LinkEntry { Rel = "alternate", Href = url }.AddAttribute("hreflang", culture));
        }

        var localizationService = _services.GetService<ILocalizationService>();
        var defaultCulture = localizationService != null ? await localizationService.GetDefaultCultureAsync() : null;
        var fallback = versions.FirstOrDefault(x => string.Equals(x.Culture, defaultCulture, StringComparison.OrdinalIgnoreCase));
        if (fallback.Url != null)
        {
            _resourceManager.RegisterLink(new LinkEntry { Rel = "alternate", Href = fallback.Url }.AddAttribute("hreflang", "x-default"));
        }

        return null;
    }
}
