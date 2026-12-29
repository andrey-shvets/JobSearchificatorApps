using JobEvaluator;
using JobEvaluator.Evaluating;
using JobSearch.Data.Evaluations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JobReviewer.Api.Tests.Infrastructure;

/// <summary>
/// Runs the Evaluator with its mock on the database of a test.
/// </summary>
public static class EvaluatorRunner
{
    /// <summary>
    /// Evaluates all waiting jobs and returns the saved evaluation of the job <paramref name="jobId"/>.
    /// </summary>
    public static async Task<CompletedEvaluation> RunAsync(string databasePath, long jobId)
    {
        var contextFolder = Directory.CreateDirectory(Path.Combine(TestDatabase.Folder, $"{Guid.NewGuid():N}"));
        await File.WriteAllTextAsync(Path.Combine(contextFolder.FullName, "cv.md"), "Ten years of .NET.");

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = TestDatabase.ConnectionString(databasePath),
                ["EvaluationContext:Folder"] = contextFolder.FullName,
                ["LogFiles:Folder"] = string.Empty,
            })
            .Build();

        await using var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddEvaluator(configuration)
            .BuildServiceProvider();

        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<EvaluationRun>().RunAsync(CancellationToken.None);
        var evaluation = await scope.ServiceProvider.GetRequiredService<IEvaluationRepository>().GetAsync(jobId, CancellationToken.None);

        return (CompletedEvaluation)evaluation!;
    }
}
