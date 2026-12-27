using JobReviewer.Api.Features.Jobs;

namespace JobReviewer.Api.Data;

internal interface IJobsRepository
{
    /// <summary>
    /// Returns one page of the jobs that pass <paramref name="filter"/>, in the given <paramref name="order"/>, and their total count.
    /// </summary>
    Task<PagedResponse<JobListItem>> GetPageAsync(JobsFilter filter, JobsOrder order, int page, int pageSize, CancellationToken cancellationToken);

    /// <summary>
    /// Returns the job with <paramref name="id"/>, or <see langword="null"/> when it does not exist.
    /// </summary>
    Task<JobDetail?> GetByIdAsync(long id, CancellationToken cancellationToken);

    /// <summary>
    /// Sets the title type of the job with <paramref name="id"/>; <see langword="false"/> when it does not exist.
    /// </summary>
    Task<bool> UpdateTitleTypeAsync(long id, string titleType, CancellationToken cancellationToken);

    /// <summary>
    /// Returns the title types present in <c>jobs</c>, alphabetically; types that differ only in case are returned once.
    /// </summary>
    Task<IReadOnlyList<string>> GetTitleTypesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Returns the workplace types present in <c>jobs</c>, alphabetically; types that differ only in case are returned once.
    /// </summary>
    Task<IReadOnlyList<string>> GetWorkplaceTypesAsync(CancellationToken cancellationToken);
}
