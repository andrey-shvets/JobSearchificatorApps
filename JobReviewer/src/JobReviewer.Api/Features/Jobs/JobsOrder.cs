namespace JobReviewer.Api.Features.Jobs;

/// <summary>
/// Validated order of the job list. Jobs with equal values are ordered by newest fetch date, then by higher job ID.
/// </summary>
/// <param name="Field">Field the list is sorted by.</param>
/// <param name="IsReversed">Whether the natural order of the field is reversed.</param>
internal sealed record JobsOrder(JobSortField Field, bool IsReversed);
