namespace JobReviewer.Api.Features.Jobs;

/// <summary>
/// Validated filters of the job list. A job must pass every filter; an empty list or <see langword="null"/> means no restriction.
/// </summary>
/// <param name="Title">Text the job title contains, ignoring case.</param>
/// <param name="Verdicts">Accepted verdicts; <c>none</c> accepts jobs without a verdict.</param>
/// <param name="TitleTypes">Accepted title types, ignoring case.</param>
/// <param name="WorkplaceTypes">Accepted workplace types, ignoring case.</param>
/// <param name="ReviewStatuses">Accepted review statuses.</param>
/// <param name="FetchedFrom">First accepted UTC day of fetching.</param>
/// <param name="FetchedTo">Last accepted UTC day of fetching.</param>
internal sealed record JobsFilter(
    string? Title,
    IReadOnlyList<string> Verdicts,
    IReadOnlyList<string> TitleTypes,
    IReadOnlyList<string> WorkplaceTypes,
    IReadOnlyList<string> ReviewStatuses,
    DateOnly? FetchedFrom,
    DateOnly? FetchedTo);
