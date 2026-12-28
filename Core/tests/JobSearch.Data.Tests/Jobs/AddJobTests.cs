using JobSearch.Data.Jobs;
using JobSearch.Data.Tests.Infrastructure;

namespace JobSearch.Data.Tests.Jobs;

public class AddJobTests
{
    [Test]
    public async Task Add_NewJob_SavesAllFields()
    {
        await using var database = await CreateDatabaseAsync();
        var jobsRepository = database.Get<IJobsRepository>();

        var jobId = await jobsRepository.AddAsync(TestJob.Job, TestJob.Metadata, CancellationToken.None);

        var savedJob = await jobsRepository.GetByIdAsync(jobId, CancellationToken.None);
        ShouldBeTestJob(savedJob, jobId);
    }

    [Test]
    public async Task Add_SameJobTwice_SavesBothUnderDifferentIds()
    {
        await using var database = await CreateDatabaseAsync();
        var jobsRepository = database.Get<IJobsRepository>();

        var firstJobId = await jobsRepository.AddAsync(TestJob.Job, TestJob.Metadata, CancellationToken.None);
        var secondJobId = await jobsRepository.AddAsync(TestJob.Job, TestJob.Metadata, CancellationToken.None);

        secondJobId.Should().NotBe(firstJobId);
        var firstJob = await jobsRepository.GetByIdAsync(firstJobId, CancellationToken.None);
        var secondJob = await jobsRepository.GetByIdAsync(secondJobId, CancellationToken.None);
        ShouldBeTestJob(firstJob, firstJobId);
        ShouldBeTestJob(secondJob, secondJobId);
    }

    private static void ShouldBeTestJob(JobDetail? savedJob, long jobId)
    {
        savedJob.Should().NotBeNull();
        savedJob.Id.Should().Be(jobId);
        savedJob.Should().BeEquivalentTo(TestJob.Job);
        savedJob.Metadata.Should().BeEquivalentTo(TestJob.Metadata);
    }

    private static async Task<TestDatabase> CreateDatabaseAsync()
    {
        var database = new TestDatabase();
        await database.Get<DatabaseMigrator>().MigrateAsync(CancellationToken.None);

        return database;
    }
}
