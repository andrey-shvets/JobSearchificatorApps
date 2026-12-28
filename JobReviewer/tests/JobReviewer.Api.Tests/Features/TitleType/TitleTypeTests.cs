using System.Net;
using System.Text;
using JobReviewer.Api.Features.TitleType;
using JobReviewer.Api.Tests.Features.Jobs;
using JobReviewer.Api.Tests.Infrastructure;
using RestEase;

namespace JobReviewer.Api.Tests.Features.TitleType;

public class TitleTypeTests
{
    private const long JobId = 4012345678;

    [Test]
    public async Task UpdateTitleType_DatabaseFileMissing_ReturnsServiceUnavailable()
    {
        var missingDatabasePath = TestDatabase.NewPath();
        await using var apiFactory = ApiFactory.Create().WithDatabase(missingDatabasePath);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var updateTitleType = () => jobsClient.UpdateTitleType(JobId, new UpdateTitleTypeRequest("QA"));

        var exception = await updateTitleType.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Test]
    public async Task UpdateTitleType_UnknownId_ReturnsNotFound()
    {
        var unknownJobId = JobId + 1;
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var updateTitleType = () => jobsClient.UpdateTitleType(unknownJobId, new UpdateTitleTypeRequest("QA"));

        var exception = await updateTitleType.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    [Arguments("Other", "QA")]
    [Arguments("Other", "SDET")]
    [Arguments("Other", "Software Developer")]
    [Arguments("QA", "Other")]
    public async Task UpdateTitleType_SeveralJobs_ReturnsNoContentAndChangesOnlyRequestedJob(string currentTitleType, string newTitleType)
    {
        var requestedJob = new JobRow(JobId) { TitleType = currentTitleType, Salary = "€70K/yr - €85K/yr" };
        var otherJob = new JobRow(JobId + 1) { TitleType = currentTitleType };
        await using var apiFactory = ApiFactory.Create().WithJobs(requestedJob, otherJob);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var response = await jobsClient.UpdateTitleType(requestedJob.JobId, new UpdateTitleTypeRequest(newTitleType));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var updatedJob = await jobsClient.GetJob(requestedJob.JobId);
        updatedJob.Metadata.TitleType.Should().Be(newTitleType);
        updatedJob.Metadata.Salary.Should().Be(requestedJob.Salary);
        var unchangedJob = await jobsClient.GetJob(otherJob.JobId);
        unchangedJob.Metadata.TitleType.Should().Be(otherJob.TitleType);
    }

    [Test]
    public async Task UpdateTitleType_ValueWithSurroundingWhitespace_StoresItTrimmed()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        await jobsClient.UpdateTitleType(JobId, new UpdateTitleTypeRequest("  Software Developer \t"));

        var job = await jobsClient.GetJob(JobId);
        job.Metadata.TitleType.Should().Be("Software Developer");
    }

    [Test]
    public async Task UpdateTitleType_SameValue_ReturnsNoContent()
    {
        var job = new JobRow(JobId) { TitleType = "QA" };
        await using var apiFactory = ApiFactory.Create().WithJobs(job);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var response = await jobsClient.UpdateTitleType(JobId, new UpdateTitleTypeRequest(job.TitleType));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task UpdateTitleType_ValueInDifferentCase_StoresConfiguredSpelling()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        await jobsClient.UpdateTitleType(JobId, new UpdateTitleTypeRequest("sdet"));

        var job = await jobsClient.GetJob(JobId);
        job.Metadata.TitleType.Should().Be("SDET");
    }

    [Test]
    public async Task UpdateTitleType_ValueNotInList_ReturnsBadRequest()
    {
        const string UnconfiguredTitleType = "Release Manager";
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var updateTitleType = () => jobsClient.UpdateTitleType(JobId, new UpdateTitleTypeRequest(UnconfiguredTitleType));

        var exception = await updateTitleType.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    [Arguments(null)]
    public async Task UpdateTitleType_BlankValue_ReturnsBadRequest(string? blankTitleType)
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var updateTitleType = () => jobsClient.UpdateTitleType(JobId, new UpdateTitleTypeRequest(blankTitleType));

        var exception = await updateTitleType.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task UpdateTitleType_NullJsonBody_ReturnsBadRequest()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(1));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        using var nullBody = new StringContent("null", Encoding.UTF8, "application/json");

        var update = () => jobsClient.UpdateTitleType(1, nullBody);

        var exception = await update.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
