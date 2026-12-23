using JobReviewer.Api.Features.Jobs;
using RestEase;

namespace JobReviewer.Api.Tests.Features.Jobs;

public interface IJobsApi
{
    [Get("api/jobs")]
    Task<PagedResponse<JobListItem>> GetJobs([Query] int? page = null, [Query] int? pageSize = null);

    [Get("api/jobs/{id}")]
    Task<JobDetail> GetJob([Path] long id);
}
