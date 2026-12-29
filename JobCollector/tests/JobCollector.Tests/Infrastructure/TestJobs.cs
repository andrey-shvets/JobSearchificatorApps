using JobCollector.Extraction;

namespace JobCollector.Tests.Infrastructure;

/// <summary>
/// Jobs with a value in every field.
/// </summary>
public static class TestJobs
{
    public static ExtractedJob First { get; } = Create("4000000001");

    public static ExtractedJob Second { get; } = Create("4000000002");

    public static ExtractedJob Third { get; } = Create("4000000003");

    public static ExtractedJob Fourth { get; } = Create("4000000004");

    public static ExtractedJob Fifth { get; } = Create("4000000005");

    private static ExtractedJob Create(string externalId) => new()
    {
        ExternalId = externalId,
        Title = $"Software Engineer {externalId}",
        Company = $"Company {externalId}",
        Location = "Warsaw, Mazowieckie, Poland",
        Description = $"Description of {externalId}.\n- C#\n- SQL",
        EmploymentType = "Full-time",
        WorkplaceType = null,
        Salary = null,
    };
}
