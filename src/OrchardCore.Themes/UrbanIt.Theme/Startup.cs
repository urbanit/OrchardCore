using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Feeds;
using OrchardCore.Modules;
using OrchardCore.ResourceManagement;

namespace UrbanIt.Theme;

public sealed class Startup : StartupBase
{
    private readonly IShellConfiguration _shellConfiguration;

    public Startup(IShellConfiguration shellConfiguration)
    {
        _shellConfiguration = shellConfiguration;
    }

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IConfigureOptions<ResourceManagementOptions>, ResourceManagementOptionsConfiguration>();

        // Ping IndexNow when public pages or posts are published, unpublished or deleted (urbanit.gr only).
        services.Configure<IndexNowOptions>(options => _shellConfiguration.GetSection("UrbanIt_IndexNow").Bind(options));
        services.AddHttpClient(IndexNowContentHandler.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(15));
        services.AddScoped<IContentHandler, IndexNowContentHandler>();

        // RSS pubDate = the post's Created date, as on the site.
        services.AddScoped<IFeedItemBuilder, PostDateFeedItemBuilder>();
    }

    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        // One address per page: send www.<host> to <host> with a permanent redirect, keeping path and query.
        app.Use(async (context, next) =>
        {
            var host = context.Request.Host;

            if (host.HasValue && host.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
            {
                var target = host.Port.HasValue
                    ? new HostString(host.Host[4..], host.Port.Value)
                    : new HostString(host.Host[4..]);

                var url = $"https://{target}{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}";
                context.Response.StatusCode = StatusCodes.Status301MovedPermanently;
                context.Response.Headers.Location = url;

                return;
            }

            await next();
        });

        // A Markdown map of the site for AI assistants (https://llmstxt.org).
        routes.MapGet("/llms.txt", LlmsTxt.WriteAsync);
    }
}
