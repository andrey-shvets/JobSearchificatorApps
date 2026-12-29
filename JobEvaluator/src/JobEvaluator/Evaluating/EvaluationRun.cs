using System.Data.Common;
using System.Diagnostics;
using JobEvaluator.Context;
using JobSearch.Data;
using JobSearch.Data.Evaluations;
using JobSearch.Data.Jobs;
using JobSearch.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace JobEvaluator.Evaluating;

/// <summary>
/// One run of the Evaluator: evaluates, one after another, all jobs without a completed evaluation.
/// </summary>
public sealed partial class EvaluationRun(
    IConfiguration configuration,
    EvaluationContextReader contextReader,
    SqliteConnectionFactory connectionFactory,
    DatabaseMigrator databaseMigrator,
    IJobsRepository jobsRepository,
    IEvaluationRepository evaluationRepository,
    IJobEvaluator jobEvaluator,
    TimeProvider timeProvider,
    ILogger<EvaluationRun> logger)
{
    private const string DatabaseSetting = "ConnectionStrings:Default";

    private static ActivitySource ActivitySource { get; } = new(nameof(JobEvaluator));

    /// <summary>
    /// Runs the evaluation. When one job fails, the failure is saved and the run continues. Evaluations saved before the run stops stay saved.
    /// </summary>
    /// <exception cref="RunStoppedException">The run cannot continue.</exception>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        using var activity = ActivitySource.StartActivity("Evaluation run");
        logger.LogAppStarted(typeof(EvaluationRun).Assembly);

        try
        {
            var (completedCount, failedCount) = await EvaluateWaitingJobsAsync(cancellationToken);
            LogRunFinished(logger, completedCount, failedCount);
        }
        catch (Exception exception)
        {
            MarkAsFailed(activity, exception);

            if (!cancellationToken.IsCancellationRequested)
                LogRunStopped(logger, exception);

            throw;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobCount} jobs wait for an evaluation. Context files: {FileCount}.")]
    private static partial void LogJobsFound(ILogger logger, int jobCount, int fileCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Evaluated: {Title}, {Company}. Score {Score}, {Verdict}.")]
    private static partial void LogJobEvaluated(ILogger logger, string title, string company, int score, Verdict verdict);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed: {Title}, {Company}.")]
    private static partial void LogJobFailed(ILogger logger, Exception exception, string title, string company);

    [LoggerMessage(Level = LogLevel.Information, Message = "The run finished: {CompletedCount} evaluations completed, {FailedCount} failed.")]
    private static partial void LogRunFinished(ILogger logger, int completedCount, int failedCount);

    [LoggerMessage(Level = LogLevel.Error, Message = "The run stopped. {Reason}")]
    private static partial void LogRunStopped(ILogger logger, Exception? exception, string reason);

    /// <summary>
    /// Logs the reason, and for an unexpected error also its details.
    /// </summary>
    private static void LogRunStopped(ILogger logger, Exception exception) =>
        LogRunStopped(logger, exception is RunStoppedException ? null : exception, exception.Message);

    private static void MarkAsFailed(Activity? activity, Exception exception) =>
        activity?.SetStatus(ActivityStatusCode.Error, exception.Message).AddException(exception);

    private async Task<(int CompletedCount, int FailedCount)> EvaluateWaitingJobsAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("Default")))
            throw new RunStoppedException($"The setting '{DatabaseSetting}' must not be empty.");

        var context = await contextReader.ReadAsync(cancellationToken);

        try
        {
            await PrepareDatabaseAsync(cancellationToken);

            return await EvaluateWaitingJobsAsync(context, cancellationToken);
        }
        catch (Exception exception) when (exception is DbException or ArgumentException)
        {
            throw new RunStoppedException($"The database in the setting '{DatabaseSetting}' cannot be used: {exception.Message}");
        }
    }

    private async Task PrepareDatabaseAsync(CancellationToken cancellationToken)
    {
        if (!connectionFactory.DatabaseFileExists())
            throw new RunStoppedException($"The database in the setting '{DatabaseSetting}' does not exist: {connectionFactory.DatabasePath}. The Collector creates it.");

        var schemaVersions = await databaseMigrator.MigrateAsync(cancellationToken);

        if (schemaVersions.IsDatabaseNewer)
            throw new RunStoppedException($"The database has schema version {schemaVersions.Database}, but this app supports only versions up to {schemaVersions.Supported}. Update the app.");
    }

    private async Task<(int CompletedCount, int FailedCount)> EvaluateWaitingJobsAsync(EvaluationContext context, CancellationToken cancellationToken)
    {
        var jobIds = await evaluationRepository.GetWaitingJobIdsAsync(cancellationToken);
        LogJobsFound(logger, jobIds.Count, context.Files.Count);
        var completedCount = 0;

        foreach (var jobId in jobIds)
        {
            var evaluation = await EvaluateAndSaveAsync(jobId, context, cancellationToken);

            if (evaluation is CompletedEvaluation)
                completedCount++;
        }

        return (completedCount, jobIds.Count - completedCount);
    }

    private async Task<Evaluation> EvaluateAndSaveAsync(long jobId, EvaluationContext context, CancellationToken cancellationToken)
    {
        using var activity = ActivitySource.StartActivity("Evaluate job");
        activity?.SetTag("JobId", jobId);

        try
        {
            var job = await jobsRepository.GetByIdAsync(jobId, cancellationToken)
                ?? throw new RunStoppedException($"The job {jobId} cannot be read: its row in 'jobs' or 'job_metadata' is missing.");

            var evaluation = await EvaluateAsync(job, context, activity, cancellationToken);
            await evaluationRepository.SaveAsync(evaluation, cancellationToken);

            return evaluation;
        }
        catch (Exception exception)
        {
            MarkAsFailed(activity, exception);
            throw;
        }
    }

    private async Task<Evaluation> EvaluateAsync(JobDetail job, EvaluationContext context, Activity? activity, CancellationToken cancellationToken)
    {
        try
        {
            var result = await jobEvaluator.EvaluateAsync(job, context, cancellationToken);
            LogJobEvaluated(logger, job.Title, job.Company, result.Score, result.Verdict);

            return new CompletedEvaluation
            {
                JobId = job.Id,
                Backend = jobEvaluator.Backend,
                Model = jobEvaluator.Model,
                InputHash = context.InputHash,
                EvaluatedAt = timeProvider.GetUtcNow(),
                Score = result.Score,
                Verdict = result.Verdict,
                Reasons = result.Reasons,
                MissingRequirements = result.MissingRequirements,
                RawResponse = result.RawResponse,
            };
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            MarkAsFailed(activity, exception);
            LogJobFailed(logger, exception, job.Title, job.Company);

            return new FailedEvaluation
            {
                JobId = job.Id,
                Backend = jobEvaluator.Backend,
                Model = jobEvaluator.Model,
                InputHash = context.InputHash,
                EvaluatedAt = timeProvider.GetUtcNow(),
                Error = exception.Message,
            };
        }
    }
}
