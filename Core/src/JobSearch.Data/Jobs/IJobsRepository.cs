namespace JobSearch.Data.Jobs;

public interface IJobsRepository
{
    /// <summary>
    /// Adds a job and returns its new ID. Does not check whether the same job was added before.
    /// </summary>
    Task<long> AddAsync(Job job, JobMetadata metadata, CancellationToken cancellationToken);

    /// <summary>
    /// Returns whether a job with <paramref name="externalId"/> is saved.
    /// </summary>
    Task<bool> ExistsAsync(string externalId, CancellationToken cancellationToken);

    /// <summary>
    /// Returns <paramref name="externalIds"/> without those of saved jobs, in the given order.
    /// </summary>
    Task<IReadOnlyList<string>> ExcludeSeenAsync(IReadOnlyList<string> externalIds, CancellationToken cancellationToken);

    /// <summary>
    /// Returns one page of the jobs that pass <paramref name="filter"/>, in the given <paramref name="order"/>, and their total count.
    /// </summary>
    /// <param name="filter">Filters a job must pass.</param>
    /// <param name="order">Order of the list.</param>
    /// <param name="titleTypeOrder">Title types in the order used when sorting by title type; the others follow, A to Z.</param>
    /// <param name="page">Page number, from 1.</param>
    /// <param name="pageSize">Jobs per page.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    Task<PagedResponse<JobListItem>> GetPageAsync(
        JobsFilter filter, JobsOrder order, IReadOnlyList<string> titleTypeOrder, int page, int pageSize, CancellationToken cancellationToken);

    /// <summary>
    /// Returns the job with <paramref name="id"/>, or <see langword="null"/> when it does not exist.
    /// </summary>
    Task<JobDetail?> GetByIdAsync(long id, CancellationToken cancellationToken);

    /// <summary>
    /// Sets the title type of the job with <paramref name="id"/>; <see langword="false"/> when it does not exist.
    /// </summary>
    Task<bool> UpdateTitleTypeAsync(long id, string titleType, CancellationToken cancellationToken);

    /// <summary>
    /// Returns the title types present in <c>job_metadata</c>, alphabetically; types that differ only in case are returned once.
    /// </summary>
    Task<IReadOnlyList<string>> GetTitleTypesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Returns the workplace types present in <c>jobs</c>, alphabetically; types that differ only in case are returned once.
    /// </summary>
    Task<IReadOnlyList<string>> GetWorkplaceTypesAsync(CancellationToken cancellationToken);
}
