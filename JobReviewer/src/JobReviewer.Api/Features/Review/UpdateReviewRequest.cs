namespace JobReviewer.Api.Features.Review;

/// <summary>
/// Changes to the review of a job. A field that is left out or <see langword="null"/> keeps its saved value.
/// </summary>
/// <param name="Status">Review status. Required when no note is sent.</param>
/// <param name="Reason">Skip reason, one of the configured ones. Required to skip a job that is not skipped yet. Allowed only together with the status <c>skipped</c>; any other status removes the saved reason.</param>
/// <param name="Note">Free-text note, stored trimmed. A blank note removes the saved one.</param>
public sealed record UpdateReviewRequest(ReviewStatus? Status = null, string? Reason = null, string? Note = null);
