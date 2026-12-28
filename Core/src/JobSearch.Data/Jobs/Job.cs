namespace JobSearch.Data.Jobs;

/// <summary>
/// A job as the Collector found it (<c>jobs</c>). It never changes after it was added.
/// </summary>
public sealed record Job
{
    /// <summary>
    /// ID of the job in its source, for example the number LinkedIn gives it.
    /// </summary>
    public required string ExternalId { get; init; }

    public required string Url { get; init; }

    public required string Title { get; init; }

    public required string Company { get; init; }

    public required string Location { get; init; }

    public required string WorkplaceType { get; init; }

    /// <summary>
    /// Job description, plain text.
    /// </summary>
    public required string Description { get; init; }

    public string? EmploymentType { get; init; }

    /// <summary>
    /// LinkedIn's match label as shown on the page.
    /// </summary>
    public string? LinkedInMatch { get; init; }

    /// <summary>
    /// Name of the search that found the job.
    /// </summary>
    public required string SearchName { get; init; }

    public required DateTimeOffset FetchedAt { get; init; }
}
