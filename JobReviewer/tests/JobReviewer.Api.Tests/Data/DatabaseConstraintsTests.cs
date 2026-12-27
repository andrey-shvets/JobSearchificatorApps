using JobReviewer.Api.Tests.Infrastructure;
using Microsoft.Data.Sqlite;

namespace JobReviewer.Api.Tests.Data;

public class DatabaseConstraintsTests
{
    [Test]
    [Arguments("Strong", "completed", 5)]
    [Arguments("maybe", "completed", 5)]
    [Arguments("strong", "running", 5)]
    [Arguments("strong", "completed", -1)]
    [Arguments("strong", "completed", 11)]
    public void InsertEvaluation_ValueNotAllowed_IsRefused(string verdict, string status, int evaluationScore)
    {
        var databasePath = TestDatabase.NewPath();
        TestDatabase.Create(databasePath);
        var jobsSeeder = new JobsSeeder(databasePath);
        jobsSeeder.CreateJobsTable();
        jobsSeeder.CreateEvaluationTable();
        jobsSeeder.InsertJobs([new JobRow(1)]);
        var evaluation = new EvaluationRow(1) { Verdict = verdict, Status = status, EvaluationScore = evaluationScore };

        var insertEvaluation = () => jobsSeeder.InsertEvaluations([evaluation]);

        insertEvaluation.Should().Throw<SqliteException>().WithMessage("*CHECK constraint failed*");
    }
}
