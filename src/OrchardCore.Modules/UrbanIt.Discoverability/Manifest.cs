using OrchardCore.Modules.Manifest;

[assembly: Module(
    Id = "UrbanIt.Discoverability",
    Name = "urbanit discoverability",
    Author = "urbanit",
    Website = "https://urbanit.gr",
    Version = "1.0.0",
    Description = "Helps search engines and AI assistants find and read the site: www to bare-domain redirect, /llms.txt, IndexNow on publish, JSON-LD and hreflang links. Configured per tenant in the DiscoverabilitySettings site setting (set by recipe).",
    Category = "Content Management",
    Tags = ["urbanit", "seo"]
)]
