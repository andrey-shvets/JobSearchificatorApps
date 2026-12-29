namespace JobSearch.Data.Jobs;

/// <summary>
/// A job as the Collector found it (<c>jobs</c>). It never changes after it was added.
/// </summary>
public record Job
{
    /// <summary>
    /// ID of the job in its source, for example the number LinkedIn gives it.
    /// </summary>
    public required string ExternalId { get; init; }

    /// <summary>
    /// Address of the job page in its source.
    /// </summary>
    public required string Url { get; init; }

    /// <summary>
    /// Job title, with the text of the page.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Company name.
    /// </summary>
    public required string Company { get; init; }

    /// <summary>
    /// Place of the job, with the text of the page: usually city, region and country, sometimes only an area.
    /// </summary>
    public required string Location { get; init; }

    /// <summary>
    /// Where the work is done: "Remote", "Hybrid" or "On-site", with the text of the page. "Unknown" when the page does not show it.
    /// </summary>
    public required string WorkplaceType { get; init; }

    /// <summary>
    /// Job description as plain text with line breaks; list items start with "- ".
    /// </summary>
    public required string Description { get; init; }

    /// <summary>
    /// How the person is employed, for example "Full-time", "Part-time" or "Contract", with the text of the page.
    /// <see langword="null"/> when the page does not show it.
    /// </summary>
    public required string? EmploymentType { get; init; }

    /// <summary>
    /// LinkedIn's own rating of how well the job fits the user's profile, with the text of the page, for example "match some".
    /// <see langword="null"/> when the page does not show it, as on LinkedIn's public pages.
    /// </summary>
    public required string? LinkedInMatch { get; init; }

    /// <summary>
    /// Unique name of the search that found the job.
    /// </summary>
    public required string SearchName { get; init; }

    /// <summary>
    /// When the Collector saved the job.
    /// </summary>
    public required DateTimeOffset FetchedAt { get; init; }
}
