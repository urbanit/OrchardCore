using System.Text.Json.Nodes;

namespace UrbanIt.Discoverability;

/// <summary>
/// Per-tenant discoverability settings. A tenant sets them with a recipe "Settings" step
/// (<c>{ "name": "Settings", "DiscoverabilitySettings": { ... } }</c>); a tenant without them uses the values a theme
/// configures in code (<c>services.Configure&lt;DiscoverabilitySettings&gt;</c>), or these defaults.
/// </summary>
public sealed class DiscoverabilitySettings
{
    /// <summary>Send www.{host} to {host} with a 301, keeping path and query.</summary>
    public bool RedirectWww { get; set; } = true;

    /// <summary>Content types listed as pages in /llms.txt and pinged to IndexNow.</summary>
    public string[] PageTypes { get; set; } = ["MarkDownPage", "FlowPage", "LiquidPage", "Blog"];

    /// <summary>Content types listed as dated articles in /llms.txt and pinged to IndexNow.</summary>
    public string[] PostTypes { get; set; } = ["BlogPost"];

    /// <summary>Serve /llms.txt.</summary>
    public bool LlmsTxt { get; set; } = true;

    /// <summary>The H1 of /llms.txt; the site name when empty.</summary>
    public string LlmsTitle { get; set; }

    /// <summary>The blockquote under the title; the home page's meta description when empty.</summary>
    public string LlmsSummary { get; set; }

    /// <summary>Markdown after the summary. "{origin}" becomes the site's address without a trailing slash.</summary>
    public string LlmsIntro { get; set; }

    /// <summary>Paths (such as "/whoami") listed first among the pages.</summary>
    public string[] PinnedPaths { get; set; } = [];

    /// <summary>Heading of the pages section when the site has one language.</summary>
    public string PagesHeading { get; set; } = "Pages";

    /// <summary>Heading of the articles section.</summary>
    public string PostsHeading { get; set; } = "Articles";

    /// <summary>
    /// For a multilingual site: culture → heading of that language's pages section, in the order given
    /// (e.g. "en" → "Pages in English", "el" → "Σελίδες στα ελληνικά"). Empty: one pages section.
    /// </summary>
    public Dictionary<string, string> CultureHeadings { get; set; } = [];

    /// <summary>Heading of the external links section.</summary>
    public string ElsewhereHeading { get; set; } = "Elsewhere";

    /// <summary>External profiles listed in /llms.txt.</summary>
    public List<DiscoverabilityLink> Elsewhere { get; set; } = [];

    /// <summary>Add &lt;link rel="alternate" hreflang&gt; between the translations of a page (needs LocalizationPart).</summary>
    public bool Hreflang { get; set; } = true;

    /// <summary>JSON-LD blocks written into the head of the pages whose path matches.</summary>
    public List<StructuredDataEntry> StructuredData { get; set; } = [];
}

public sealed class DiscoverabilityLink
{
    public string Name { get; set; }

    public string Url { get; set; }
}

public sealed class StructuredDataEntry
{
    /// <summary>Request paths, such as "/" or "/el". Compared without a trailing slash, ignoring case.</summary>
    public string[] Paths { get; set; } = [];

    /// <summary>The JSON-LD object, written as-is.</summary>
    public JsonObject Data { get; set; }
}
