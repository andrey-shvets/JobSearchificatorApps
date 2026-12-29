using JobEvaluator.Evaluating;
using JobEvaluator.Tests.Infrastructure;

namespace JobEvaluator.Tests.Evaluating;

public class EvaluationRunStopTests
{
    private const string DatabaseSetting = "ConnectionStrings:Default";

    [Test]
    [Arguments("")]
    [Arguments("JobSearch.db")]
    public async Task Run_ConnectionStringNotUsable_StopsAndNamesSetting(string connectionString)
    {
        await using var evaluator = new TestEvaluator(jobEvaluator: null, (DatabaseSetting, connectionString));

        var exception = await Assert.That(() => evaluator.RunAsync()).Throws<RunStoppedException>();

        await Assert.That(exception!.Message).Contains(DatabaseSetting);
    }

    [Test]
    public async Task Run_DatabaseFileMissing_StopsAndDoesNotCreateIt()
    {
        await using var evaluator = new TestEvaluator();

        var exception = await Assert.That(() => evaluator.RunAsync()).Throws<RunStoppedException>();

        await Assert.That(exception!.Message).Contains(DatabaseSetting);
        await Assert.That(evaluator.DatabaseExists).IsFalse();
    }

    [Test]
    public async Task Run_FileIsNotDatabase_StopsAndNamesSetting()
    {
        await using var evaluator = new TestEvaluator();
        await evaluator.CreateDatabaseFileAsync(new string('x', 5000));

        var exception = await Assert.That(() => evaluator.RunAsync()).Throws<RunStoppedException>();

        await Assert.That(exception!.Message).Contains(DatabaseSetting);
    }

    [Test]
    public async Task Run_DatabaseNewerThanSupported_Stops()
    {
        await using var evaluator = new TestEvaluator();
        await evaluator.CreateNewerDatabaseAsync();

        var exception = await Assert.That(() => evaluator.RunAsync()).Throws<RunStoppedException>();

        await Assert.That(exception!.Message).Contains("schema version");
    }

    [Test]
    public async Task Run_ContextNotUsable_StopsBeforeDatabaseIsOpened()
    {
        const string ContextSetting = "EvaluationContext:Folder";
        await using var evaluator = new TestEvaluator(jobEvaluator: null, (ContextSetting, string.Empty));

        var exception = await Assert.That(() => evaluator.RunAsync()).Throws<RunStoppedException>();

        await Assert.That(exception!.Message).Contains(ContextSetting);
    }

    [Test]
    [Arguments("ConnectionStrings:Default", "", "must not be empty")]
    [Arguments("EvaluationContext:Folder", "", "must not be empty")]
    [Arguments("EvaluationContext:Folder", null, "must not be empty")]
    [Arguments("EvaluationContext:Folder", "missing-context-folder", "does not exist: missing-context-folder")]
    public async Task Run_WrongSetting_StopsAndNamesProblem(string setting, string? value, string expectedProblem)
    {
        await using var evaluator = new TestEvaluator(jobEvaluator: null, (setting, value));

        var exception = await Assert.That(() => evaluator.RunAsync()).Throws<RunStoppedException>();

        await Assert.That(exception!.Message).Contains($"'{setting}' {expectedProblem}");
    }

    [Test]
    public async Task Run_DatabaseFileMissing_StopsAndNamesProblem()
    {
        await using var evaluator = new TestEvaluator();

        var exception = await Assert.That(() => evaluator.RunAsync()).Throws<RunStoppedException>();

        await Assert.That(exception!.Message).Contains("'ConnectionStrings:Default' does not exist");
    }
}
