using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Feeds;
using OrchardCore.Modules;

namespace UrbanIt.Discoverability;

public sealed class Startup : StartupBase
{
    private readonly IShellConfiguration _shellConfiguration;

    public Startup(IShellConfiguration shellConfiguration)
    {
        _shellConfiguration = shellConfiguration;
    }

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<DiscoverabilitySettingsAccessor>();

        // Ping IndexNow when public pages or posts are published, unpublished or deleted (listed hosts only).
        services.Configure<IndexNowOptions>(options => _shellConfiguration.GetSection("UrbanIt_IndexNow").Bind(options));
        services.AddHttpClient(IndexNowContentHandler.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(15));
        services.AddScoped<IContentHandler, IndexNowContentHandler>();

        // RSS pubDate = the post's Created date, as on the site.
        services.AddScoped<IFeedItemBuilder, PostDateFeedItemBuilder>();

        // JSON-LD from settings, and hreflang links between translations.
        services.Configure<MvcOptions>(options => options.Filters.Add<StructuredDataFilter>());
        services.AddScoped<IContentDisplayDriver, HreflangDisplayDriver>();
    }

    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        // One address per page: send www.<host> to <host> with a permanent redirect, keeping path and query.
        app.Use(async (context, next) =>
        {
            var host = context.Request.Host;

            if (host.HasValue && host.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
            {
                var (_, settings) = await context.RequestServices.GetRequiredService<DiscoverabilitySettingsAccessor>().GetAsync();

                if (settings.RedirectWww)
                {
                    var target = host.Port.HasValue
                        ? new HostString(host.Host[4..], host.Port.Value)
                        : new HostString(host.Host[4..]);

                    context.Response.StatusCode = StatusCodes.Status301MovedPermanently;
                    context.Response.Headers.Location = $"https://{target}{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}";

                    return;
                }
            }

            await next();
        });

        // A Markdown map of the site for AI assistants (https://llmstxt.org).
        routes.MapGet("/llms.txt", LlmsTxt.WriteAsync);
    }
}
