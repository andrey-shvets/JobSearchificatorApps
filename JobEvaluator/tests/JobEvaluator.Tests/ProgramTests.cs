using System.Reflection;
using System.Text.Json;
using JobEvaluator.Evaluating;
using JobEvaluator.Tests.Infrastructure;
using JobSearch.Data.Evaluations;
using Microsoft.Extensions.Configuration;

namespace JobEvaluator.Tests;

/// <summary>
/// The console app, started in the test process through its entry point.
/// </summary>
public class ProgramTests
{
    [Test]
    public async Task Main_WaitingJobs_SavesEvaluationsAndReturnsZero()
    {
        await using var evaluator = new TestEvaluator();
        var jobIds = await evaluator.CreateDatabaseAsync(TestJobs.First, TestJobs.Second);

        var exitCode = await RunConsoleAsync(evaluator.Arguments);

        await Assert.That(exitCode).IsEqualTo(0);

        foreach (var jobId in jobIds)
        {
            var evaluation = await Assert.That(await evaluator.GetEvaluationAsync(jobId)).IsTypeOf<CompletedEvaluation>();
            await Assert.That(evaluation!.Backend).IsEqualTo("mock");
        }
    }

    [Test]
    public async Task Main_RunStopped_ReturnsOne()
    {
        await using var evaluatorWithoutDatabase = new TestEvaluator();

        var exitCode = await RunConsoleAsync(evaluatorWithoutDatabase.Arguments);

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(evaluatorWithoutDatabase.DatabaseExists).IsFalse();
    }

    [Test]
    public async Task Main_LogFolderConfigured_WritesStartAndEndToLogFile()
    {
        var logFolder = Path.Combine(AppContext.BaseDirectory, $"logs-{Guid.NewGuid():N}");
        var versionWithCommit = typeof(EvaluationRun).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        var version = versionWithCommit.Split('+')[0];
        await using var evaluator = new TestEvaluator(settings: ("LogFiles:Folder", logFolder));
        await evaluator.CreateDatabaseAsync(TestJobs.First, TestJobs.Second);

        try
        {
            await RunConsoleAsync(evaluator.Arguments);

            var filePath = Directory.GetFiles(logFolder, "JobEvaluator-logs-*.json").Single();
            var lines = await File.ReadAllLinesAsync(filePath);
            var messages = lines.Select(line => JsonSerializer.Deserialize<JsonElement>(line).GetProperty("RenderedMessage").GetString()).ToArray();

            await Assert.That(Path.GetFileName(filePath)).Matches("^JobEvaluator-logs-[0-9]{8}[.]json$");
            await Assert.That(messages[0]).IsEqualTo($"JobEvaluator {version} started.");
            await Assert.That(messages[^1]).IsEqualTo("The run finished: 2 evaluations completed, 0 failed.");
        }
        finally
        {
            if (Directory.Exists(logFolder))
                Directory.Delete(logFolder, recursive: true);
        }
    }

    [Test]
    public async Task AppSettings_Defaults_LogToLogsFolder()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .Build();

        await Assert.That(configuration["LogFiles:Folder"]).IsEqualTo("logs");
        await Assert.That(configuration["Serilog:MinimumLevel:Default"]).IsEqualTo("Information");
    }

    private static async Task<int> RunConsoleAsync(string[] arguments)
    {
        var entryPoint = System.Reflection.Assembly.Load("JobEvaluator.Console").EntryPoint!;

        // The entry point blocks until the run ends.
        var exitCode = await Task.Run(() => entryPoint.Invoke(null, BindingFlags.DoNotWrapExceptions, null, [arguments], null));

        return (int)exitCode!;
    }
}
