using JobSearch.Data.Jobs;

namespace JobEvaluator.Tests.Infrastructure;

/// <summary>
/// Jobs that differ in all texts the evaluator needs.
/// </summary>
public static class TestJobs
{
    public static Job First { get; } = CreateJob("4012345671", "Software Engineer", "Payment services in .NET.");

    public static Job Second { get; } = CreateJob("4012345672", "Senior SDET", "Test automation for a web shop.");

    public static Job Third { get; } = CreateJob("4012345673", "Backend Developer", "APIs for a logistics company.");

    private static Job CreateJob(string externalId, string title, string description) => new()
    {
        ExternalId = externalId,
        Url = $"https://www.linkedin.com/jobs/view/{externalId}/",
        Title = title,
        Company = $"Company of {title}",
        Location = "Poland",
        WorkplaceType = "Remote",
        Description = description,
        EmploymentType = "Full-time",
        LinkedInMatch = null,
        SearchName = "Test search",
        FetchedAt = new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero),
    };
}
