using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OrchardCore.Admin;
using OrchardCore.ResourceManagement;

namespace UrbanIt.Discoverability;

/// <summary>
/// Writes the JSON-LD blocks of <see cref="DiscoverabilitySettings.StructuredData"/> into the head (HeadScript
/// resources) of the front-end pages whose path matches.
/// </summary>
public sealed class StructuredDataFilter : IAsyncResultFilter
{
    private static readonly JsonSerializerOptions _json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly DiscoverabilitySettingsAccessor _settings;
    private readonly IResourceManager _resourceManager;

    public StructuredDataFilter(DiscoverabilitySettingsAccessor settings, IResourceManager resourceManager)
    {
        _settings = settings;
        _resourceManager = resourceManager;
    }

    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if ((context.Result is ViewResult || context.Result is PageResult) && !AdminAttribute.IsApplied(context.HttpContext))
        {
            var (_, settings) = await _settings.GetAsync();
            var path = Normalize(context.HttpContext.Request.Path.Value);

            foreach (var entry in settings.StructuredData ?? [])
            {
                if (entry.Data != null && entry.Paths?.Any(p => string.Equals(Normalize(p), path, StringComparison.OrdinalIgnoreCase)) == true)
                {
                    // Relaxed escaping keeps Greek readable; "</" is escaped so the JSON can never close the script element.
                    var json = entry.Data.ToJsonString(_json).Replace("</", "<\\/", StringComparison.Ordinal);
                    _resourceManager.RegisterHeadScript(new HtmlString($"<script type=\"application/ld+json\">{json}</script>"));
                }
            }
        }

        await next();
    }

    private static string Normalize(string path) => "/" + (path ?? string.Empty).Trim('/');
}
