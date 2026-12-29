using System.Reflection;
using System.Text.Json;
using JobReviewer.Api.Tests.Features.Jobs;
using JobReviewer.Api.Tests.Infrastructure;

namespace JobReviewer.Api.Tests.Logging;

public class LoggingTests
{
    [Test]
    public async Task Startup_LogFolderConfigured_WritesStartWithVersionToLogFile()
    {
        var versionWithCommit = typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        var version = versionWithCommit.Split('+')[0];

        var entries = await LogEntriesOfOneRequestAsync();

        var messages = entries.Select(entry => entry.GetProperty("RenderedMessage").GetString());
        await Assert.That(messages).Contains($"JobReviewer.Api {version} started.");
    }

    [Test]
    public async Task GetJobs_RealSettings_WritesNoInformationOfAspNetCore()
    {
        var entries = await LogEntriesOfOneRequestAsync();

        var informationSources = entries
            .Where(entry => entry.GetProperty("Level").GetString() == "Information")
            .Select(entry => entry.GetProperty("Properties").GetProperty("SourceContext").GetString()!)
            .ToArray();

        await Assert.That(informationSources).IsNotEmpty();
        await Assert.That(informationSources.Where(source => source.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal))).IsEmpty();
    }

    /// <summary>
    /// Runs the API for one request and returns the entries of its log file.
    /// </summary>
    private static async Task<JsonElement[]> LogEntriesOfOneRequestAsync()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, $"logs-{Guid.NewGuid():N}");

        try
        {
            await using (var apiFactory = ApiFactory.Create().WithConfiguration("LogFiles:Folder", folder))
            {
                var jobsClient = apiFactory.ClientFor<IJobsApi>();
                await jobsClient.GetJobs();
            }

            // The file is closed when the API stops.
            var filePath = Directory.GetFiles(folder, "JobReviewer.Api-logs-*.json").Single();
            var lines = await File.ReadAllLinesAsync(filePath);

            return [.. lines.Select(line => JsonSerializer.Deserialize<JsonElement>(line))];
        }
        finally
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }
}
