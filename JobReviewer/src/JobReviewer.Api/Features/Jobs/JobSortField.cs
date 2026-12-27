namespace JobReviewer.Api.Features.Jobs;

/// <summary>
/// Field the job list is sorted by. Each one has a natural order, which <see cref="JobsOrder.IsReversed"/> turns around.
/// </summary>
internal enum JobSortField
{
    /// <summary>Newest first.</summary>
    FetchedAt,

    /// <summary>Best verdict first, then the higher score; jobs without a verdict are always last.</summary>
    Verdict,

    /// <summary>A to Z.</summary>
    Title,

    /// <summary>A to Z.</summary>
    Company,

    /// <summary>A to Z.</summary>
    Location,

    /// <summary>Configured order, then the other title types A to Z.</summary>
    TitleType,

    /// <summary>Declared order.</summary>
    ReviewStatus,

    /// <summary>Labels A to Z; jobs without a label are always last.</summary>
    LinkedInMatch,
}
