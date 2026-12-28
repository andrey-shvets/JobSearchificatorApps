using JobSearch.Data.Review;

namespace JobSearch.Data.Jobs;

/// <summary>
/// One job with its evaluation and review.
/// </summary>
/// <param name="Id">Job ID.</param>
/// <param name="ExternalId">ID of the job in its source, for example the number LinkedIn gives it.</param>
/// <param name="Url">LinkedIn job URL.</param>
/// <param name="Title">Job title.</param>
/// <param name="Company">Company name.</param>
/// <param name="Location">Job location.</param>
/// <param name="WorkplaceType">Workplace type as shown on LinkedIn.</param>
/// <param name="TitleType">Title classification.</param>
/// <param name="Description">Job description, plain text.</param>
/// <param name="EmploymentType">Employment type, if shown.</param>
/// <param name="Salary">Salary as free text, if known.</param>
/// <param name="LinkedInMatch">LinkedIn's match label as shown on the page.</param>
/// <param name="SearchName">Name of the configured search that found the job.</param>
/// <param name="FetchedAt">When the Collector saved the job.</param>
/// <param name="Verdict">Evaluation verdict; <see langword="null"/> unless the evaluation is completed.</param>
/// <param name="EvaluationScore">Evaluation score, 0–10; <see langword="null"/> unless the evaluation is completed.</param>
/// <param name="EvaluationStatus">Evaluation status; <see langword="null"/> when the job has not been evaluated.</param>
/// <param name="Reasons">Evaluation reasons; <see langword="null"/> unless the evaluation is completed.</param>
/// <param name="MissingRequirements">Requirements the CV does not meet; <see langword="null"/> unless the evaluation is completed.</param>
/// <param name="Model">Model that evaluated the job; <see langword="null"/> when the job has not been evaluated.</param>
/// <param name="EvaluatedAt">When the job was evaluated; <see langword="null"/> when the job has not been evaluated.</param>
/// <param name="EvaluationError">Error of a failed evaluation; <see langword="null"/> otherwise.</param>
/// <param name="ReviewStatus">Review status; <see cref="Review.ReviewStatus.New"/> when the job has no review.</param>
/// <param name="ReviewReason">Skip reason of the review.</param>
/// <param name="ReviewNote">Free-text note of the review.</param>
/// <param name="ReviewUpdatedAt">When the review was last saved; <see langword="null"/> when the job has no review.</param>
public sealed record JobDetail(
    long Id,
    string ExternalId,
    string Url,
    string Title,
    string Company,
    string Location,
    string WorkplaceType,
    string TitleType,
    string Description,
    string? EmploymentType,
    string? Salary,
    string? LinkedInMatch,
    string SearchName,
    DateTimeOffset FetchedAt,
    Verdict? Verdict,
    int? EvaluationScore,
    EvaluationStatus? EvaluationStatus,
    IReadOnlyList<string>? Reasons,
    IReadOnlyList<string>? MissingRequirements,
    string? Model,
    DateTimeOffset? EvaluatedAt,
    string? EvaluationError,
    ReviewStatus ReviewStatus,
    string? ReviewReason,
    string? ReviewNote,
    DateTimeOffset? ReviewUpdatedAt);
