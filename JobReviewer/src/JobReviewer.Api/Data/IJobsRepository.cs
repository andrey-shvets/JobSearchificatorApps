using JobReviewer.Api.Features.Jobs;

namespace JobReviewer.Api.Data;

internal interface IJobsRepository
{
    /// <summary>
    /// Returns one page of jobs, newest fetched first; an empty page when the <c>jobs</c> table does not exist.
    /// </summary>
    Task<PagedResponse<JobListItem>> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken);
}
