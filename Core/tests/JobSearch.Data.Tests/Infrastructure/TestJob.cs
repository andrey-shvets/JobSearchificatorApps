using JobSearch.Data.Jobs;

namespace JobSearch.Data.Tests.Infrastructure;

/// <summary>
/// A job with a value in every field.
/// </summary>
public static class TestJob
{
    public static Job Job { get; } = new()
    {
        ExternalId = "4012345678",
        Url = "https://www.linkedin.com/jobs/view/4012345678/",
        Title = "Software Engineer",
        Company = "Acme",
        Location = "Poland",
        WorkplaceType = "Remote",
        Description = "Test automation for payment services.",
        EmploymentType = "Full-time",
        LinkedInMatch = "match some",
        SearchName = "Poland remote",
        FetchedAt = new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero),
    };

    public static JobMetadata Metadata { get; } = new()
    {
        TitleType = "Software Developer",
        Salary = "€70K/yr - €85K/yr",
    };
}
