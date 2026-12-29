namespace JobCollector.Extraction;

/// <summary>
/// The fields a job page shows.
/// </summary>
public sealed record ExtractedJob
{
    /// <summary>
    /// ID LinkedIn gives the job.
    /// </summary>
    public required string ExternalId { get; init; }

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
    /// Job description, plain text with line breaks; list items start with "- ".
    /// </summary>
    public required string Description { get; init; }

    /// <summary>
    /// How the person is employed, for example "Full-time", "Part-time" or "Contract", with the text of the page.
    /// <see langword="null"/> when the page does not show it.
    /// </summary>
    public required string? EmploymentType { get; init; }

    /// <summary>
    /// Where the work is done: "Remote", "Hybrid" or "On-site", with the text of the page.
    /// <see langword="null"/> when the page does not show it, as on LinkedIn's public pages.
    /// </summary>
    public required string? WorkplaceType { get; init; }

    /// <summary>
    /// Salary that the page shows in a field of its own, as free text with its currency and period. A salary that is only mentioned in
    /// <see cref="Description"/> is not included. <see langword="null"/> when the page has no such field, as on LinkedIn's public pages.
    /// </summary>
    public required string? Salary { get; init; }
}
