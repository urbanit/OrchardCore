using System.Text.RegularExpressions;

namespace UrbanIt.Theme;

/// <summary>
/// Per-tenant analytics settings, stored as a site property named "UrbanItAnalyticsSettings"
/// and set with the Settings recipe step (see Recipes/urbanit-analytics.recipe.json).
/// When no container ID is set, the theme renders no consent banner and loads no Google script.
/// </summary>
public sealed partial class UrbanItAnalyticsSettings
{
    /// <summary>Google Tag Manager container ID, for example "GTM-ABC1234".</summary>
    public string GtmContainerId { get; set; }

    public bool IsEnabled => !string.IsNullOrEmpty(GtmContainerId) && ContainerIdPattern().IsMatch(GtmContainerId);

    [GeneratedRegex("^GTM-[A-Z0-9]{4,12}$")]
    private static partial Regex ContainerIdPattern();
}
