using JobReviewer.Api.Features.Review;

namespace JobReviewer.Api.Features.Jobs;

/// <summary>
/// One row of the job list.
/// </summary>
/// <param name="Id">LinkedIn job ID.</param>
/// <param name="Title">Job title.</param>
/// <param name="Company">Company name.</param>
/// <param name="Location">Job location.</param>
/// <param name="TitleType">Title classification.</param>
/// <param name="Verdict">Evaluation verdict; <see langword="null"/> unless the evaluation is completed.</param>
/// <param name="EvaluationScore">Evaluation score, 0–10; <see langword="null"/> unless the evaluation is completed.</param>
/// <param name="EvaluationStatus">Evaluation status; <see langword="null"/> when the job has not been evaluated.</param>
/// <param name="LinkedInMatch">LinkedIn's match label as shown on the page.</param>
/// <param name="ReviewStatus">Review status; <see cref="Review.ReviewStatus.New"/> when the job has no review.</param>
/// <param name="FetchedAt">When the Collector saved the job.</param>
public sealed record JobListItem(
    long Id,
    string Title,
    string Company,
    string Location,
    string TitleType,
    Verdict? Verdict,
    int? EvaluationScore,
    EvaluationStatus? EvaluationStatus,
    string? LinkedInMatch,
    ReviewStatus ReviewStatus,
    DateTimeOffset FetchedAt);
