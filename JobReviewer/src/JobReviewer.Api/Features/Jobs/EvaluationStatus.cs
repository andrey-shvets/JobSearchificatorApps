namespace JobReviewer.Api.Features.Jobs;

/// <summary>
/// Status of a job's evaluation (<c>evaluation.status</c>).
/// </summary>
public enum EvaluationStatus
{
    /// <summary>The evaluation produced a verdict and a score.</summary>
    Completed,

    /// <summary>The evaluation failed; the Evaluator retries it on its next run.</summary>
    Failed,
}
