namespace JobReviewer.Api.Features.Jobs;

/// <summary>
/// Evaluation verdict of a job (<c>evaluation.verdict</c>), best first.
/// </summary>
public enum Verdict
{
    /// <summary>The job fits.</summary>
    Match,

    /// <summary>The job may fit.</summary>
    Maybe,

    /// <summary>The job does not fit.</summary>
    No,
}
