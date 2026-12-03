using Microsoft.Extensions.Options;
using OrchardCore.ResourceManagement;

namespace UrbanIt.Theme;

/// <summary>
/// Registers the urbanit stylesheets and scripts. Everything is served from this theme's
/// wwwroot (~/UrbanIt.Theme/...); nothing is loaded from a CDN.
/// </summary>
public sealed class ResourceManagementOptionsConfiguration : IConfigureOptions<ResourceManagementOptions>
{
    public const string Version = "1.0.0";

    private static readonly ResourceManifest _manifest;

    static ResourceManagementOptionsConfiguration()
    {
        _manifest = new ResourceManifest();

        // The urbanit Bootstrap 5.3 theme, compiled from urbanitDesign/bootstrap (replaces bootstrap.css).
        // It declares the self-hosted woff2 fonts (font-display: swap) relative to itself.
        _manifest
            .DefineStyle("urbanit-bootstrap")
            .SetUrl("~/UrbanIt.Theme/vendor/urbanit-bootstrap/urbanit-bootstrap.min.css", "~/UrbanIt.Theme/vendor/urbanit-bootstrap/urbanit-bootstrap.css")
            .SetVersion("5.3.3");

        // Tokens from urbanitDesign/design-system/tokens.json plus the site's own rules.
        _manifest
            .DefineStyle("urbanit")
            .SetDependencies("urbanit-bootstrap")
            .SetUrl("~/UrbanIt.Theme/css/urbanit.css", "~/UrbanIt.Theme/css/urbanit.css")
            .SetVersion(Version);

        // Sets data-bs-theme from prefers-color-scheme before first paint (Night mode).
        _manifest
            .DefineScript("urbanit-color-scheme")
            .SetUrl("~/UrbanIt.Theme/js/color-scheme.js", "~/UrbanIt.Theme/js/color-scheme.js")
            .SetVersion(Version);

        // Cookie consent; loads Google Tag Manager only after the visitor accepts.
        _manifest
            .DefineScript("urbanit-consent")
            .SetUrl("~/UrbanIt.Theme/js/consent.js", "~/UrbanIt.Theme/js/consent.js")
            .SetVersion(Version);
    }

    public void Configure(ResourceManagementOptions options)
    {
        options.ResourceManifests.Add(_manifest);
    }
}
