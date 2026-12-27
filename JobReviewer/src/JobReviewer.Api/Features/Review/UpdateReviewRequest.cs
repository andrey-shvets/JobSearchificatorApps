namespace JobReviewer.Api.Features.Review;

/// <summary>
/// New review of a job.
/// </summary>
/// <param name="Status">Review status; required.</param>
/// <param name="Reason">Skip reason, one of the configured ones. Required to skip a job; when omitted for a job that is already skipped, its reason is kept. Not allowed for other statuses.</param>
/// <param name="Note">Optional free-text note; stored trimmed, blank stored as <see langword="null"/>.</param>
public sealed record UpdateReviewRequest(ReviewStatus? Status, string? Reason, string? Note);
