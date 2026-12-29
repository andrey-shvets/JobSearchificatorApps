using JobSearch.Data.Jobs;
using JobSearch.Data.Tests.Infrastructure;

namespace JobSearch.Data.Tests.Jobs;

public class JobExistsTests
{
    [Test]
    public async Task Exists_SavedJob_ReturnsTrue()
    {
        await using var database = await TestDatabase.CreateMigratedAsync();
        var jobsRepository = database.Get<IJobsRepository>();
        await jobsRepository.AddAsync(TestJob.Job, TestJob.Metadata, CancellationToken.None);

        var exists = await jobsRepository.ExistsAsync(TestJob.Job.ExternalId, CancellationToken.None);

        exists.Should().BeTrue();
    }

    [Test]
    public async Task Exists_UnknownExternalId_ReturnsFalse()
    {
        await using var database = await TestDatabase.CreateMigratedAsync();
        var jobsRepository = database.Get<IJobsRepository>();
        await jobsRepository.AddAsync(TestJob.Job, TestJob.Metadata, CancellationToken.None);

        var exists = await jobsRepository.ExistsAsync("4099999999", CancellationToken.None);

        exists.Should().BeFalse();
    }
}
