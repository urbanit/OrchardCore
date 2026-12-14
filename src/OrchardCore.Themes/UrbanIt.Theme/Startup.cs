using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Modules;
using OrchardCore.ResourceManagement;

namespace UrbanIt.Theme;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IConfigureOptions<ResourceManagementOptions>, ResourceManagementOptionsConfiguration>();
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
    }
}
