using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Modules;
using OrchardCore.ResourceManagement;
using UrbanIt.Discoverability;

namespace UrbanIt.Theme;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IConfigureOptions<ResourceManagementOptions>, ResourceManagementOptionsConfiguration>();

        // Discoverability (the UrbanIt.Discoverability module, a dependency of this theme) with urbanit.gr's own values.
        // A tenant can override them with the DiscoverabilitySettings site setting.
        services.Configure<DiscoverabilitySettings>(settings =>
        {
            settings.LlmsIntro = "The website of Sotirios Roussos. Home: {origin}/";
            settings.PinnedPaths = ["/whoami"];
            settings.Elsewhere =
            [
                new DiscoverabilityLink { Name = "LinkedIn", Url = "https://www.linkedin.com/in/urbanit/" },
                new DiscoverabilityLink { Name = "GitHub", Url = "https://github.com/urbanit/" },
            ];
        });
    }
}
