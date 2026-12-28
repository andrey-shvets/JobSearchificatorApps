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
    /// LinkedIn job URL.
    /// </summary>
    public required string Url { get; init; }

    /// <summary>
    /// Job title.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Company name.
    /// </summary>
    public required string Company { get; init; }

    /// <summary>
    /// Job location.
    /// </summary>
    public required string Location { get; init; }

    /// <summary>
    /// Workplace type as shown on LinkedIn.
    /// </summary>
    public required string WorkplaceType { get; init; }

    /// <summary>
    /// Job description, plain text.
    /// </summary>
    public required string Description { get; init; }

    /// <summary>
    /// Employment type, if shown.
    /// </summary>
    public required string? EmploymentType { get; init; }

    /// <summary>
    /// LinkedIn's match label as shown on the page.
    /// </summary>
    public required string? LinkedInMatch { get; init; }

    /// <summary>
    /// Name of the search that found the job.
    /// </summary>
    public required string SearchName { get; init; }

    /// <summary>
    /// When the Collector saved the job.
    /// </summary>
    public required DateTimeOffset FetchedAt { get; init; }
}
