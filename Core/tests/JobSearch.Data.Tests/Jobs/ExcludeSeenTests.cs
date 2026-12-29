using JobSearch.Data.Jobs;
using JobSearch.Data.Tests.Infrastructure;

namespace JobSearch.Data.Tests.Jobs;

public class ExcludeSeenTests
{
    [Test]
    public Task ExcludeSeen_SomeJobsSaved_ReturnsOthersInGivenOrder() =>
        ShouldReturnAsync(savedIds: ["20", "40"], givenIds: ["50", "20", "10", "40", "30"], expectedIds: ["50", "10", "30"]);

    [Test]
    public Task ExcludeSeen_NoJobsSaved_ReturnsAll() =>
        ShouldReturnAsync(savedIds: [], givenIds: ["20", "10"], expectedIds: ["20", "10"]);

    [Test]
    public Task ExcludeSeen_AllJobsSaved_ReturnsNothing() =>
        ShouldReturnAsync(savedIds: ["10", "20"], givenIds: ["20", "10"], expectedIds: []);

    [Test]
    public Task ExcludeSeen_EmptyList_ReturnsNothing() =>
        ShouldReturnAsync(savedIds: ["10"], givenIds: [], expectedIds: []);

    private static async Task ShouldReturnAsync(string[] savedIds, string[] givenIds, string[] expectedIds)
    {
        await using var database = await TestDatabase.CreateMigratedAsync();
        var jobsRepository = database.Get<IJobsRepository>();

        foreach (var savedId in savedIds)
            await jobsRepository.AddAsync(TestJob.Job with { ExternalId = savedId }, TestJob.Metadata, CancellationToken.None);

        var newIds = await jobsRepository.ExcludeSeenAsync(givenIds, CancellationToken.None);

        newIds.Should().Equal(expectedIds);
    }
}
