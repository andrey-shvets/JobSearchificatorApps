using JobCollector.Browser;

namespace JobCollector.Tests.Infrastructure;

/// <summary>
/// LinkedIn pages that the Collector loaded on 2026-12-29, without scripts, styles, images and forms.
/// </summary>
public static class StoredPages
{
    public static LoadedPage Search => new(new Uri("https://www.linkedin.com/jobs/search"), Read("search.html"));

    public static LoadedPage Job(string externalId) => new(new Uri($"https://www.linkedin.com/jobs/view/{externalId}/"), Read($"job-{externalId}.html"));

    /// <summary>
    /// Returns the expected description of a stored job page.
    /// </summary>
    public static string DescriptionOf(string externalId) => Read($"job-{externalId}.description.txt");

    // Git may change the line endings on checkout.
    private static string Read(string fileName) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "LinkedInPublic", fileName)).ReplaceLineEndings("\n");
}
