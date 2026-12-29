using System.Data.Common;
using JobCollector.Browser;
using JobCollector.Extraction;
using JobCollector.TitleTypes;
using JobSearch.Data;
using JobSearch.Data.Jobs;
using JobSearch.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobCollector.Collecting;

/// <summary>
/// One run of the Collector: opens the search and saves the jobs that are not saved yet.
/// </summary>
public sealed partial class CollectRun(
    SettingsCheck settingsCheck,
    DatabaseMigrator databaseMigrator,
    IPageLoader pageLoader,
    ISearchPageExtractor searchPageExtractor,
    IJobPageExtractor jobPageExtractor,
    TitleTypeClassifier titleTypeClassifier,
    IJobsRepository jobsRepository,
    TimeProvider timeProvider,
    IOptions<SearchOptions> searchOptions,
    IOptions<CollectingOptions> collectingOptions,
    ILogger<CollectRun> logger)
{
    private const string UnknownWorkplaceType = "Unknown";

    private SearchOptions Search => searchOptions.Value;

    private CollectingOptions Collecting => collectingOptions.Value;

    /// <summary>
    /// Runs the search. Jobs saved before an error stay saved.
    /// </summary>
    /// <exception cref="RunStoppedException">The run cannot continue.</exception>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        logger.LogAppStarted(typeof(CollectRun).Assembly);

        try
        {
            var savedJobCount = await CollectAsync(cancellationToken);
            LogRunFinished(logger, savedJobCount);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogRunStopped(logger, exception);
            throw;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "The search '{SearchName}' shows {JobCount} jobs.")]
    private static partial void LogJobsFound(ILogger logger, int jobCount, string searchName);

    [LoggerMessage(Level = LogLevel.Information, Message = "{NewJobCount} of {JobCount} jobs in the batch are new.")]
    private static partial void LogBatch(ILogger logger, int newJobCount, int jobCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Saved: {Title}, {Company} ({Url}).")]
    private static partial void LogJobSaved(ILogger logger, string title, string company, string url);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Skipped: the link {Url} leads to another job, {Address}.")]
    private static partial void LogOtherJobShown(ILogger logger, string url, Uri address);

    [LoggerMessage(Level = LogLevel.Information, Message = "The run finished: {SavedJobCount} jobs saved.")]
    private static partial void LogRunFinished(ILogger logger, int savedJobCount);

    [LoggerMessage(Level = LogLevel.Error, Message = "The run stopped. {Reason}")]
    private static partial void LogRunStopped(ILogger logger, Exception? exception, string reason);

    /// <summary>
    /// Logs the reason, and for an unexpected error also its details.
    /// </summary>
    private static void LogRunStopped(ILogger logger, Exception exception) =>
        LogRunStopped(logger, exception is RunStoppedException ? null : exception, exception.Message);

    /// <summary>
    /// Returns the number of saved jobs.
    /// </summary>
    private async Task<int> CollectAsync(CancellationToken cancellationToken)
    {
        settingsCheck.Run();
        await PrepareDatabaseAsync(cancellationToken);

        try
        {
            return await CollectNewJobsAsync(cancellationToken);
        }
        catch (DbException exception)
        {
            throw new RunStoppedException($"The database in the setting 'ConnectionStrings:Default' cannot be used: {exception.Message}");
        }
    }

    private async Task<int> CollectNewJobsAsync(CancellationToken cancellationToken)
    {
        var searchPage = await pageLoader.LoadAsync(Search.Link, cancellationToken);
        var jobLinks = searchPageExtractor.Extract(searchPage);
        LogJobsFound(logger, jobLinks.Count, Search.Name);

        var savedJobCount = 0;

        foreach (var batch in jobLinks.Chunk(Collecting.BatchSize).Take(Collecting.MaxBatches))
            savedJobCount += await CollectAsync(batch, cancellationToken);

        return savedJobCount;
    }

    private async Task PrepareDatabaseAsync(CancellationToken cancellationToken)
    {
        var schemaVersions = await CreateAndMigrateDatabaseAsync(cancellationToken);

        if (schemaVersions.IsDatabaseNewer)
            throw new RunStoppedException($"The database has schema version {schemaVersions.Database}, but this app supports only versions up to {schemaVersions.Supported}. Update the app.");
    }

    private async Task<SchemaVersions> CreateAndMigrateDatabaseAsync(CancellationToken cancellationToken)
    {
        try
        {
            await databaseMigrator.CreateIfNotExistsAsync(cancellationToken);

            return await databaseMigrator.MigrateAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is DbException or ArgumentException)
        {
            throw new RunStoppedException($"The database in the setting 'ConnectionStrings:Default' cannot be opened or migrated: {exception.Message}");
        }
    }

    private async Task<int> CollectAsync(JobLink[] batch, CancellationToken cancellationToken)
    {
        var newExternalIds = await jobsRepository.ExcludeSeenAsync([.. batch.Select(link => link.ExternalId)], cancellationToken);
        LogBatch(logger, newExternalIds.Count, batch.Length);
        var savedJobCount = 0;

        foreach (var link in batch.Where(link => newExternalIds.Contains(link.ExternalId)))
        {
            await PauseAsync(cancellationToken);

            if (await SaveJobAsync(link, cancellationToken))
                savedJobCount++;
        }

        return savedJobCount;
    }

    private async Task PauseAsync(CancellationToken cancellationToken)
    {
        var pauseRange = Collecting.MaxPause - Collecting.MinPause;
        var pause = Collecting.MinPause + pauseRange * Random.Shared.NextDouble();
        await Task.Delay(pause, timeProvider, cancellationToken);
    }

    /// <summary>
    /// Returns <see langword="false"/> when the link leads to another job, which is not saved.
    /// </summary>
    private async Task<bool> SaveJobAsync(JobLink link, CancellationToken cancellationToken)
    {
        var page = await pageLoader.LoadAsync(link.Url, cancellationToken);
        var extractedJob = jobPageExtractor.Extract(page);

        // One such job must not stop the run: it would stop every later run at the same place.
        if (extractedJob.ExternalId != link.ExternalId)
        {
            LogOtherJobShown(logger, link.Url, page.Address);
            return false;
        }

        var job = new Job
        {
            ExternalId = extractedJob.ExternalId,
            Url = link.Url,
            Title = extractedJob.Title,
            Company = extractedJob.Company,
            Location = extractedJob.Location,
            WorkplaceType = extractedJob.WorkplaceType ?? UnknownWorkplaceType,
            Description = extractedJob.Description,
            EmploymentType = extractedJob.EmploymentType,
            LinkedInMatch = null,
            SearchName = Search.Name,
            FetchedAt = timeProvider.GetUtcNow(),
        };

        var metadata = new JobMetadata { TitleType = titleTypeClassifier.Classify(job.Title), Salary = extractedJob.Salary };
        await jobsRepository.AddAsync(job, metadata, cancellationToken);
        LogJobSaved(logger, job.Title, job.Company, job.Url);

        return true;
    }
}
