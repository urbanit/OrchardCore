namespace UrbanIt.Theme;

/// <summary>
/// IndexNow settings. Defaults suit urbanit.gr; override per tenant in the "UrbanIt_IndexNow" configuration section
/// (for example App_Data/Sites/{tenant}/appsettings.json or OrchardCore__UrbanIt_IndexNow__Hosts__0).
/// </summary>
public sealed class IndexNowOptions
{
    /// <summary>Public by design: IndexNow checks it against https://{host}/{Key}.txt.</summary>
    public string Key { get; set; } = "cb6f41642b5641989d3fd65ea833ff58";

    /// <summary>Only sites whose Base URL host is listed here submit, so staging and local copies never do.</summary>
    public string[] Hosts { get; set; } = ["urbanit.gr"];

    public string Endpoint { get; set; } = "https://api.indexnow.org/IndexNow";
}
