using JobEvaluator.Evaluating;
using JobEvaluator.Tests.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JobEvaluator.Tests;

public class EvaluatorServiceCollectionExtensionsTests
{
    [Test]
    public async Task AddEvaluator_MockEvaluator_EvaluatesWithMock()
    {
        await using var evaluator = new TestEvaluator();
        var jobIds = await evaluator.CreateDatabaseAsync(TestJobs.First);

        await evaluator.RunAsync();

        var evaluation = await evaluator.GetEvaluationAsync(jobIds[0]);
        await Assert.That(evaluation).IsNotNull();
        await Assert.That(evaluation!.Backend).IsEqualTo("mock");
        await Assert.That(evaluation.Model).IsEqualTo("mock");
    }

    [Test]
    public async Task AddEvaluator_RealServices_CreatesRun()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["LogFiles:Folder"] = string.Empty })
            .Build();

        await using var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddEvaluator(configuration)
            .BuildServiceProvider();

        await using var scope = services.CreateAsyncScope();

        var run = scope.ServiceProvider.GetService<EvaluationRun>();

        await Assert.That(run).IsNotNull();
    }
}
