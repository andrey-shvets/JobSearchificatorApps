namespace JobReviewer.Api.Features.Options;

/// <summary>
/// Value lists the frontend offers as choices.
/// </summary>
/// <param name="ReviewStatuses">Review statuses, in declared order.</param>
/// <param name="Verdicts">Evaluation verdicts, in declared order.</param>
/// <param name="SkipReasons">Reasons for skipping a job, in configured order.</param>
public sealed record OptionsResponse(
    IReadOnlyList<string> ReviewStatuses,
    IReadOnlyList<string> Verdicts,
    IReadOnlyList<string> SkipReasons);
