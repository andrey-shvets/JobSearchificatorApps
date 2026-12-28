namespace JobReviewer.Api.Tests.Infrastructure;

/// <summary>
/// A job to seed, with its <c>job_metadata</c>. Required columns have defaults, so a test sets only what it checks.
/// </summary>
public sealed record JobRow(long JobId)
{
    public string ExternalId { get; init; } = "123";

    public string Url { get; init; } = "https://www.linkedin.com/jobs/view/1/";

    public string Title { get; init; } = "Software Engineer";

    public string Company { get; init; } = "Company";

    public string Location { get; init; } = "Remote";

    public string WorkplaceType { get; init; } = "Remote";

    public string TitleType { get; init; } = "Other";

    public string Description { get; init; } = "Description";

    public string? EmploymentType { get; init; }

    public string? Salary { get; init; }

    public string? LinkedInMatch { get; init; }

    public string SearchName { get; init; } = "Search";

    public DateTimeOffset FetchedAt { get; init; } = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
}
