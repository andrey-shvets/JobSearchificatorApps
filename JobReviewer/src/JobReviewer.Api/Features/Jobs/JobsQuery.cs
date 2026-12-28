using System.Globalization;
using JobReviewer.Api.Features.Options;
using JobSearch.Data.Jobs;

namespace JobReviewer.Api.Features.Jobs;

/// <summary>
/// Query parameters of the job list. Blank values of the filters and of <paramref name="Sort"/> are ignored.
/// </summary>
/// <param name="Title">Text the job title contains.</param>
/// <param name="Verdict">Verdicts, or <c>none</c> for jobs without one; repeatable.</param>
/// <param name="TitleType">Title types; repeatable.</param>
/// <param name="WorkplaceType">Workplace types; repeatable.</param>
/// <param name="ReviewStatus">Review statuses; repeatable.</param>
/// <param name="FetchedFrom">First UTC day of fetching, <c>yyyy-MM-dd</c>.</param>
/// <param name="FetchedTo">Last UTC day of fetching, <c>yyyy-MM-dd</c>.</param>
/// <param name="Sort">Field to sort by: <c>fetchedAt</c> (default), <c>verdict</c>, <c>title</c>, <c>company</c>, <c>location</c>, <c>titleType</c>, <c>reviewStatus</c> or <c>linkedInMatch</c>.</param>
/// <param name="Reverse">Whether the natural order of the field is reversed.</param>
/// <param name="Page">Page number, from 1.</param>
/// <param name="PageSize">Jobs per page.</param>
internal sealed record JobsQuery(
    string? Title,
    string[]? Verdict,
    string[]? TitleType,
    string[]? WorkplaceType,
    string[]? ReviewStatus,
    string? FetchedFrom,
    string? FetchedTo,
    string? Sort,
    bool Reverse = false,
    int Page = 1,
    int PageSize = JobsPaging.DefaultPageSize)
{
    private static IReadOnlyList<string> SortFields { get; } = FilterChoices.NamesOf<JobSortField>();

    /// <summary>
    /// Converts the filter parameters; adds an entry to <paramref name="errors"/> for each invalid one.
    /// </summary>
    public JobsFilter ToFilter(Dictionary<string, string[]> errors)
    {
        var title = Title?.Trim();

        if (string.IsNullOrEmpty(title))
            title = null;

        var verdicts = ParseChoices("verdict", Verdict, FilterChoices.Verdicts, errors);
        var reviewStatuses = ParseChoices("reviewStatus", ReviewStatus, FilterChoices.ReviewStatuses, errors);
        var fetchedFrom = ParseDate("fetchedFrom", FetchedFrom, errors);
        var fetchedTo = ParseDate("fetchedTo", FetchedTo, errors);

        if (fetchedFrom > fetchedTo)
            errors.Add("fetchedFrom", ["Must not be later than fetchedTo."]);

        return new JobsFilter(
            title,
            verdicts,
            ChoiceList.Clean(TitleType ?? []),
            ChoiceList.Clean(WorkplaceType ?? []),
            reviewStatuses,
            fetchedFrom,
            fetchedTo);
    }

    /// <summary>
    /// Converts the sort parameters; adds an entry to <paramref name="errors"/> when the field is unknown.
    /// </summary>
    public JobsOrder ToOrder(Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(Sort))
            return new JobsOrder(JobSortField.FetchedAt, Reverse);

        var sortField = ChoiceList.Find(SortFields, Sort.Trim());

        if (sortField is not null)
            return new JobsOrder(Enum.Parse<JobSortField>(sortField, ignoreCase: true), Reverse);

        errors.Add("sort", [ChoiceList.MustBeOneOf(SortFields)]);

        return new JobsOrder(JobSortField.FetchedAt, Reverse);
    }

    private static string[] ParseChoices(string parameter, string[]? values, IReadOnlyList<string> choices, Dictionary<string, string[]> errors)
    {
        var requestedValues = ChoiceList.Clean(values ?? []);
        var knownValues = requestedValues.Select(value => ChoiceList.Find(choices, value)).OfType<string>().ToArray();

        if (knownValues.Length < requestedValues.Length)
            errors.Add(parameter, [ChoiceList.MustBeOneOf(choices)]);

        return knownValues;
    }

    private static DateOnly? ParseDate(string parameter, string? value, Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return date;

        errors.Add(parameter, ["Must be a date in the format yyyy-MM-dd."]);

        return null;
    }
}
