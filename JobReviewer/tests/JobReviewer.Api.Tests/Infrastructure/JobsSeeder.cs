using System.Globalization;
using System.Text.Json;
using Dapper;
using Microsoft.Data.Sqlite;

namespace JobReviewer.Api.Tests.Infrastructure;

/// <summary>
/// Writes the tables other apps own. Stands in for the shared repository the Collector and Evaluator will use;
/// when that exists, it replaces this class.
/// </summary>
public sealed class JobsSeeder(string databasePath)
{
    private static string SchemaFolder { get; } = Path.Combine(AppContext.BaseDirectory, "Infrastructure", "Schema");

    public void CreateJobsTable() => Execute(File.ReadAllText(Path.Combine(SchemaFolder, "jobs.sql")));

    public void CreateEvaluationTable() => Execute(File.ReadAllText(Path.Combine(SchemaFolder, "evaluation.sql")));

    public void DropTable(string table) => Execute($"DROP TABLE {table}");

    public void InsertJobs(IEnumerable<JobRow> jobs)
    {
        const string InsertSql = """
            INSERT INTO jobs (job_id, url, title, company, location, workplace_type, title_type, description,
                              employment_type, salary, easy_apply, linkedin_match, search_name, fetched_at)
            VALUES (@JobId, @Url, @Title, @Company, @Location, @WorkplaceType, @TitleType, @Description,
                    @EmploymentType, @Salary, @EasyApply, @LinkedInMatch, @SearchName, @FetchedAt)
            """;

        var parameters = jobs.Select(job => new
        {
            job.JobId,
            job.Url,
            job.Title,
            job.Company,
            job.Location,
            job.WorkplaceType,
            job.TitleType,
            job.Description,
            job.EmploymentType,
            job.Salary,
            job.EasyApply,
            job.LinkedInMatch,
            job.SearchName,
            FetchedAt = ToIsoUtc(job.FetchedAt),
        });

        Execute(InsertSql, parameters);
    }

    public void InsertEvaluations(IEnumerable<EvaluationRow> evaluations)
    {
        const string InsertSql = """
            INSERT INTO evaluation (job_id, evaluation_score, verdict, reasons, missing_requirements, backend, model, input_hash, status, error, evaluated_at)
            VALUES (@JobId, @EvaluationScore, @Verdict, @Reasons, @MissingRequirements, @Backend, @Model, @InputHash, @Status, @Error, @EvaluatedAt)
            """;

        var parameters = evaluations.Select(evaluation => new
        {
            evaluation.JobId,
            evaluation.EvaluationScore,
            evaluation.Verdict,
            Reasons = ToJsonArray(evaluation.Reasons),
            MissingRequirements = ToJsonArray(evaluation.MissingRequirements),
            evaluation.Backend,
            evaluation.Model,
            evaluation.InputHash,
            evaluation.Status,
            evaluation.Error,
            EvaluatedAt = ToIsoUtc(evaluation.EvaluatedAt),
        });

        Execute(InsertSql, parameters);
    }

    // design.md: timestamps are ISO 8601 UTC text, e.g. 2026-12-22T10:15:00Z.
    private static string ToIsoUtc(DateTimeOffset value) =>
        value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    // design.md: reasons and missing_requirements are TEXT holding a JSON array of strings.
    private static string? ToJsonArray(IReadOnlyList<string>? values)
    {
        if (values is null)
            return null;

        return JsonSerializer.Serialize(values);
    }

    private void Execute(string sql, object? parameters = null)
    {
        using var connection = new SqliteConnection(TestDatabase.ConnectionString(databasePath));
        connection.Execute(sql, parameters);
    }
}
