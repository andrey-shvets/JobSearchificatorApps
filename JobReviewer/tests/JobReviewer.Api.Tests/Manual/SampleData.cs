using JobReviewer.Api.Tests.Infrastructure;

namespace JobReviewer.Api.Tests.Manual;

/// <summary>
/// Varied jobs and evaluations for looking at the UI. More than one page of the job list; job 1 is the newest.
/// </summary>
internal static class SampleData
{
    private const int JobCount = 60;

    private static DateTimeOffset NewestFetch { get; } = new(2026, 12, 23, 9, 30, 0, TimeSpan.Zero);

    private static (string Title, string TitleType)[] Titles { get; } =
    [
        ("Senior Software Engineer (.NET)", "Software Developer"),
        ("SDET", "SDET"),
        ("QA Automation Engineer", "QA"),
        ("Engineering Manager", "Other"),
        ("Senior Software Development Engineer in Test, Payments Platform and Developer Experience (Remote, EMEA)", "SDET"),
        ("Backend Developer", "Software Developer"),
        ("Manual QA Tester", "QA"),
    ];

    private static string[] Companies { get; } = ["Acme", "Globex", "Initech", "Umbrella International Holdings GmbH", "Hooli"];

    private static (string Location, string WorkplaceType)[] Locations { get; } =
        [("Berlin, Germany", "Hybrid"), ("European Union", "Remote"), ("Warsaw, Mazowieckie, Poland", "On-site")];

    private static string?[] LinkedInMatches { get; } = ["match", null, "match some", "missing some"];

    private static string[] Verdicts { get; } = ["strong", "stretch", "weak", "skip"];

    public static JobRow[] Jobs() => [.. Enumerable.Range(1, JobCount).Select(Job)];

    /// <summary>
    /// Evaluations of <see cref="Jobs"/>: every sixth job has none, and every sixth has a failed one.
    /// </summary>
    public static EvaluationRow[] Evaluations() =>
        [.. Enumerable.Range(1, JobCount).Where(id => id % 6 != 0).Select(Evaluation)];

    private static JobRow Job(int id)
    {
        var (title, titleType) = Titles[id % Titles.Length];
        var (location, workplaceType) = Locations[id % Locations.Length];
        var hasOptionalFields = id % 2 == 0;

        var job = new JobRow(id)
        {
            Url = "https://www.linkedin.com/jobs/",
            Title = title,
            Company = Companies[id % Companies.Length],
            Location = location,
            WorkplaceType = workplaceType,
            TitleType = titleType,
            Description = Description(id),
            LinkedInMatch = LinkedInMatches[id % LinkedInMatches.Length],
            SearchName = "Sample search",
            FetchedAt = NewestFetch.AddHours(-5 * (id - 1)),
        };

        if (!hasOptionalFields)
            return job;

        return job with { EmploymentType = "Full-time", Salary = "€80,000 - €95,000", EasyApply = true };
    }

    private static string Description(int id)
    {
        const string ShortDescription = """
            About the role
            You will build and test services used by thousands of customers.

            Requirements
            - 5+ years with C# and .NET
            - Experience with automated API and UI tests
            - Good written English
            """;

        if (id % 3 != 0)
            return ShortDescription;

        // Long enough to scroll.
        return string.Join("\n\n", Enumerable.Repeat(ShortDescription, 8));
    }

    private static EvaluationRow Evaluation(int id)
    {
        var evaluation = new EvaluationRow(id) { Model = "sample-model", EvaluatedAt = NewestFetch.AddHours(1) };

        if (id % 6 == 5)
            return evaluation with { Status = "failed", EvaluationScore = null, Reasons = null, MissingRequirements = null, Error = "Response did not match the schema." };

        var verdictIndex = id % Verdicts.Length;

        string[] missingRequirements = [];

        if (verdictIndex > 0)
            missingRequirements = ["Kubernetes in production", "German at B2 level"];

        return evaluation with
        {
            Verdict = Verdicts[verdictIndex],
            EvaluationScore = 9 - 2 * verdictIndex,
            Reasons = ["Matches the target role", "Core stack is C# and .NET"],
            MissingRequirements = missingRequirements,
        };
    }
}
