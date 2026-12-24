using JobReviewer.Api.Features.Jobs;
using RestEase;

namespace JobReviewer.UI.Tests.Features.Jobs;

/// <summary>
/// The API calls that supply the values expected on the page.
/// </summary>
public interface IJobsApi
{
    [Get("api/jobs")]
    Task<PagedResponse<JobListItem>> GetJobs(
        [Query] string? title = null,
        [Query] IEnumerable<string>? verdict = null,
        [Query] IEnumerable<string>? titleType = null,
        [Query] IEnumerable<string>? workplaceType = null,
        [Query] IEnumerable<string>? reviewStatus = null,
        [Query] string? fetchedFrom = null,
        [Query] string? fetchedTo = null);

    [Get("api/jobs/{id}")]
    Task<JobDetail> GetJob([Path] long id);
}
