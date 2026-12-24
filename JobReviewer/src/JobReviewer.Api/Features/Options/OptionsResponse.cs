namespace JobReviewer.Api.Features.Options;

/// <summary>
/// Value lists the frontend offers as choices.
/// </summary>
/// <param name="ReviewStatuses">Review statuses, in declared order.</param>
/// <param name="VerdictFilters">Choices of the verdict filter: evaluation verdicts in declared order, then <c>none</c>.</param>
/// <param name="SkipReasons">Reasons for skipping a job, in configured order.</param>
/// <param name="TitleTypeChoices">Title types a job can be set to, in configured order.</param>
/// <param name="TitleTypes">Title types present in <c>jobs</c>: configured ones in configured order, then the rest alphabetically.</param>
/// <param name="WorkplaceTypes">Workplace types present in <c>jobs</c>, alphabetically.</param>
public sealed record OptionsResponse(
    IReadOnlyList<string> ReviewStatuses,
    IReadOnlyList<string> VerdictFilters,
    IReadOnlyList<string> SkipReasons,
    IReadOnlyList<string> TitleTypeChoices,
    IReadOnlyList<string> TitleTypes,
    IReadOnlyList<string> WorkplaceTypes);
