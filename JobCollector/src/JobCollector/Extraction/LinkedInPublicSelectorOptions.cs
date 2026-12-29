namespace JobCollector.Extraction;

/// <summary>
/// CSS selectors for LinkedIn's public pages, from <c>selectors.json</c>.
/// </summary>
public sealed class LinkedInPublicSelectorOptions
{
    public const string SectionKey = "Selectors:LinkedInPublic";

    /// <summary>
    /// Job card on the search page; it holds the external ID.
    /// </summary>
    public string JobCard { get; set; } = string.Empty;

    /// <summary>
    /// Element of the job page that holds the external ID.
    /// </summary>
    public string ExternalId { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Company { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string EmploymentType { get; set; } = string.Empty;
}
