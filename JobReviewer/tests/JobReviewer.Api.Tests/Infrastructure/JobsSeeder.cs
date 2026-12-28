using System.Globalization;
using System.Text.Json;
using Dapper;
using JobSearch.Data;
using Microsoft.Data.Sqlite;

namespace JobReviewer.Api.Tests.Infrastructure;

/// <summary>
/// Creates the tables and writes the rows that other apps own, with IDs chosen by the test.
/// </summary>
public sealed class JobsSeeder(string databasePath)
{
    public void CreateTables()
    {
        foreach (var script in MigrationScript.All)
        {
            Execute(script.Sql);
            SetVersion(script.Version);
        }
    }

    public void SetVersion(int version) => Execute($"PRAGMA user_version = {version}");

    public void DropTable(string table) => Execute($"DROP TABLE {table}");

    public void InsertJobs(IEnumerable<JobRow> jobs)
    {
        const string InsertSql = """
            INSERT INTO jobs (job_id, external_id, url, title, company, location, workplace_type, description,
                              employment_type, linkedin_match, search_name, fetched_at)
            VALUES (@JobId, @ExternalId, @Url, @Title, @Company, @Location, @WorkplaceType, @Description,
                    @EmploymentType, @LinkedInMatch, @SearchName, @FetchedAt);

            INSERT INTO job_metadata (job_id, title_type, salary) VALUES (@JobId, @TitleType, @Salary);
            """;

        var parameters = jobs.Select(job => new
        {
            job.JobId,
            job.ExternalId,
            job.Url,
            job.Title,
            job.Company,
            job.Location,
            job.WorkplaceType,
            job.TitleType,
            job.Description,
            job.EmploymentType,
            job.Salary,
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
