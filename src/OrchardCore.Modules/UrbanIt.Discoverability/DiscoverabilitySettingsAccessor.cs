using Microsoft.Extensions.Options;
using OrchardCore.Settings;

namespace UrbanIt.Discoverability;

/// <summary>
/// The tenant's settings: the DiscoverabilitySettings site setting when a recipe has set it, otherwise what code
/// configured (a theme's Startup), otherwise the defaults.
/// </summary>
public sealed class DiscoverabilitySettingsAccessor
{
    private readonly ISiteService _siteService;
    private readonly DiscoverabilitySettings _configured;

    public DiscoverabilitySettingsAccessor(ISiteService siteService, IOptions<DiscoverabilitySettings> configured)
    {
        _siteService = siteService;
        _configured = configured.Value;
    }

    public async Task<(ISite Site, DiscoverabilitySettings Settings)> GetAsync()
    {
        var site = await _siteService.GetSiteSettingsAsync();

        return (site, Get(site));
    }

    public DiscoverabilitySettings Get(ISite site)
        => site.Properties.ContainsKey(nameof(DiscoverabilitySettings)) ? site.As<DiscoverabilitySettings>() : _configured;
}
