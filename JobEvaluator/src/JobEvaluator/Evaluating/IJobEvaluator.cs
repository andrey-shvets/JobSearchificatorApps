using JobEvaluator.Context;
using JobSearch.Data.Jobs;

namespace JobEvaluator.Evaluating;

/// <summary>
/// Judges how well a job fits the user.
/// </summary>
public interface IJobEvaluator
{
    /// <summary>
    /// What runs the model; saved with each evaluation.
    /// </summary>
    string Backend { get; }

    /// <summary>
    /// Name of the model; saved with each evaluation.
    /// </summary>
    string Model { get; }

    /// <summary>
    /// Evaluates <paramref name="job"/>. Any exception means that the evaluation of this job failed, except when <paramref name="cancellationToken"/> was canceled.
    /// </summary>
    Task<EvaluationResult> EvaluateAsync(Job job, EvaluationContext context, CancellationToken cancellationToken);
}
