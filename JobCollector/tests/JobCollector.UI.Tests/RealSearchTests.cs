using JobCollector.Collecting;
using JobSearch.Data.Jobs;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JobCollector.UI.Tests;

/// <summary>
/// Runs the whole Collector on LinkedIn, so it runs only when it is started by hand. A failure means that LinkedIn changed its pages or
/// blocks them.
/// </summary>
public class RealSearchTests
{
    private const string SearchLink =
        "https://www.linkedin.com/jobs/search?keywords=.NET&location=Poland&geoId=105072130&trk=public_jobs_jobs-search-bar_search-submit&position=1&pageNum=0";

    [Test]
    [Explicit]
    public async Task Run_RealSearch_SavesCompleteJobs()
    {
        var databasePath = Path.Combine(AppContext.BaseDirectory, $"{Guid.NewGuid():N}.db");

        try
        {
            await using var services = CreateServices(databasePath);
            await using var scope = services.CreateAsyncScope();

            await scope.ServiceProvider.GetRequiredService<CollectRun>().RunAsync(CancellationToken.None);

            var jobsRepository = scope.ServiceProvider.GetRequiredService<IJobsRepository>();
            var firstJob = await jobsRepository.GetByIdAsync(1, CancellationToken.None);
            var secondJob = await jobsRepository.GetByIdAsync(2, CancellationToken.None);
            ShouldBeComplete(firstJob);
            ShouldBeComplete(secondJob);
        }
        finally
        {
            File.Delete(databasePath);
        }
    }

    private static void ShouldBeComplete(Job? job)
    {
        job.Should().NotBeNull();
        job.ExternalId.Should().MatchRegex("^[0-9]+$");
        job.Url.Should().Be($"https://www.linkedin.com/jobs/view/{job.ExternalId}/");
        job.Title.Should().NotBeNullOrWhiteSpace();
        job.Company.Should().NotBeNullOrWhiteSpace();
        job.Location.Should().NotBeNullOrWhiteSpace();
        job.Description.Should().NotBeNullOrWhiteSpace();
    }

    /// <summary>
    /// The Collector with the settings files of the app and a new database, limited to two jobs.
    /// </summary>
    private static ServiceProvider CreateServices(string databasePath)
    {
        // Without pooling the file is closed after each use, so it can be deleted.
        var connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath, Pooling = false }.ToString();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .AddJsonFile("selectors.json")
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = connectionString,
                ["LogFiles:Folder"] = string.Empty,
                ["Search:Link"] = SearchLink,
                ["Collecting:BatchSize"] = "2",
            })
            .Build();

        return new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddCollector(configuration)
            .BuildServiceProvider();
    }
}
