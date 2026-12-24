using JobReviewer.Api.Features.Review;
using JobReviewer.Api.Tests.Features.Jobs;
using JobReviewer.Api.Tests.Infrastructure;

namespace JobReviewer.Api.Tests.Manual;

/// <summary>
/// Not a test: runs the API with sample data for looking at the UI, until stopped with Ctrl+C.
/// </summary>
public class SeededApi
{
    // The API's launch profile port, which the UI's proxy.conf.json points at.
    private const int Port = 5224;

    [Test]
    [Explicit]
    public async Task Run(CancellationToken cancellationToken)
    {
        const string SkipReason = "Salary too low";

        await using var apiFactory = ApiFactory.Create()
            .WithJobs(SampleData.Jobs())
            .WithEvaluations(SampleData.Evaluations())
            .WithConfiguration("Review:SkipReasons:0", SkipReason);
        apiFactory.StartServer(Port);

        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        await jobsClient.UpdateReview(2, new UpdateReviewRequest(ReviewStatus.Applied, null, "Applied through the company site."));
        await jobsClient.UpdateReview(3, new UpdateReviewRequest(ReviewStatus.Skipped, SkipReason, null));

        await Task.Delay(Timeout.Infinite, cancellationToken);
    }
}
