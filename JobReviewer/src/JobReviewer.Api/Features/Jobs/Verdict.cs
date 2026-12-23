namespace JobReviewer.Api.Features.Jobs;

/// <summary>
/// Evaluation verdict of a job (<c>evaluation.verdict</c>), best first.
/// </summary>
public enum Verdict
{
    /// <summary>All core requirements are covered.</summary>
    Strong,

    /// <summary>A core requirement is only partly covered, or a non-core one is unmet.</summary>
    Stretch,

    /// <summary>A core requirement or several required items are unmet.</summary>
    Weak,

    /// <summary>The job hits a hard stop of the candidate.</summary>
    Skip,
}
