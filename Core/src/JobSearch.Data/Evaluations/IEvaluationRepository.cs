namespace JobSearch.Data.Evaluations;

public interface IEvaluationRepository
{
    /// <summary>
    /// Returns the IDs of the jobs without a completed evaluation, in the order in which the jobs were added.
    /// </summary>
    Task<IReadOnlyList<long>> GetWaitingJobIdsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Returns the evaluation of the job with <paramref name="jobId"/>, or <see langword="null"/> when it has none.
    /// </summary>
    Task<Evaluation?> GetAsync(long jobId, CancellationToken cancellationToken);

    /// <summary>
    /// Saves <paramref name="evaluation"/> and replaces a failed one of the same job. A completed one stays as it is.
    /// </summary>
    Task SaveAsync(Evaluation evaluation, CancellationToken cancellationToken);
}
