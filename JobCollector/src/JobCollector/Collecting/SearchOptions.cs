namespace JobCollector.Collecting;

/// <summary>
/// The search to run, configuration section <c>Search</c>.
/// </summary>
public sealed class SearchOptions
{
    public const string SectionKey = "Search";

    /// <summary>
    /// Unique name of the search.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// LinkedIn search link, with its filters.
    /// </summary>
    public string Link { get; set; } = string.Empty;
}
