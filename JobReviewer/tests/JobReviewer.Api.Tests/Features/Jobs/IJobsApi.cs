using JobReviewer.Api.Features.Review;
using JobReviewer.Api.Features.TitleType;
using JobSearch.Data.Jobs;
using RestEase;

namespace JobReviewer.Api.Tests.Features.Jobs;

public interface IJobsApi
{
    [Get("api/jobs")]
    Task<PagedResponse<JobListItem>> GetJobs(
        [Query] int? page = null,
        [Query] int? pageSize = null,
        [Query] string? title = null,
        [Query] IEnumerable<string>? verdict = null,
        [Query] IEnumerable<string>? titleType = null,
        [Query] IEnumerable<string>? workplaceType = null,
        [Query] IEnumerable<string>? reviewStatus = null,
        [Query] string? fetchedFrom = null,
        [Query] string? fetchedTo = null,
        [Query] string? sort = null,
        [Query] bool? reverse = null);

    /// <summary>
    /// Sends any text as <c>reverse</c>, which the typed parameter of <see cref="GetJobs"/> cannot express.
    /// </summary>
    [Get("api/jobs")]
    Task<PagedResponse<JobListItem>> GetJobsWithRawReverse([Query] string reverse);

    [Get("api/jobs/{id}")]
    Task<JobDetail> GetJob([Path] long id);

    /// <summary>
    /// Sends the trace of the caller. Returns the raw response, so that an error status does not throw.
    /// </summary>
    [AllowAnyStatusCode]
    [Get("api/jobs/{id}")]
    Task<HttpResponseMessage> GetJobWithTraceParent([Path] long id, [Header("traceparent")] string traceParent);

    [Put("api/jobs/{id}/title-type")]
    Task<HttpResponseMessage> UpdateTitleType([Path] long id, [Body] UpdateTitleTypeRequest request);

    /// <summary>
    /// Sends a raw body, for requests the typed <see cref="UpdateTitleTypeRequest"/> cannot express.
    /// </summary>
    [Put("api/jobs/{id}/title-type")]
    Task<HttpResponseMessage> UpdateTitleType([Path] long id, [Body] HttpContent body);

    [Patch("api/jobs/{id}/review")]
    Task<HttpResponseMessage> UpdateReview([Path] long id, [Body] UpdateReviewRequest request);

    /// <summary>
    /// Sends a raw body, for requests the typed <see cref="UpdateReviewRequest"/> cannot express.
    /// </summary>
    [Patch("api/jobs/{id}/review")]
    Task<HttpResponseMessage> UpdateReview([Path] long id, [Body] HttpContent body);
}
