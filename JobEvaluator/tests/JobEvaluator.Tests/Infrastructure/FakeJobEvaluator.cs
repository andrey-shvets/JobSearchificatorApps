using JobEvaluator.Context;
using JobEvaluator.Evaluating;
using JobSearch.Data.Jobs;

namespace JobEvaluator.Tests.Infrastructure;

/// <summary>
/// Returns <see cref="TestResults.Result"/> for every job, after running the action the test set for that job.
/// </summary>
public sealed class FakeJobEvaluator : IJobEvaluator
{
    public string Backend => "test backend";

    public string Model => "test model";

    /// <summary>
    /// The received jobs and contexts, in the order of the calls.
    /// </summary>
    public List<(Job Job, EvaluationContext Context)> Calls { get; } = [];

    private Dictionary<string, Func<Task>> Actions { get; } = [];

    public void Before(Job job, Func<Task> action) => Actions[job.ExternalId] = action;

    public void Fail(Job job, Exception exception) => Before(job, () => Task.FromException(exception));

    public async Task<EvaluationResult> EvaluateAsync(Job job, EvaluationContext context, CancellationToken cancellationToken)
    {
        Calls.Add((job, context));

        if (Actions.TryGetValue(job.ExternalId, out var action))
            await action();

        cancellationToken.ThrowIfCancellationRequested();

        return TestResults.Result;
    }
}
