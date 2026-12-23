using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using Dapper;
using JobReviewer.Api.Features.Jobs;
using JobReviewer.Api.Features.Review;

namespace JobReviewer.Api.Data;

internal sealed class JobsRepository(SqliteConnectionFactory connectionFactory) : IJobsRepository
{
    private const string CompletedEvaluationColumns = """
        CASE WHEN e.status = 'completed' THEN e.verdict END AS Verdict,
        CASE WHEN e.status = 'completed' THEN e.evaluation_score END AS EvaluationScore,
        e.status AS EvaluationStatus
        """;

    private const string NoEvaluationColumns = "NULL AS Verdict, NULL AS EvaluationScore, NULL AS EvaluationStatus";

    private const string EvaluationJoin = "LEFT JOIN evaluation e ON e.job_id = j.job_id";

    private const string CompletedEvaluationDetailColumns = """
        CASE WHEN e.status = 'completed' THEN e.reasons END AS Reasons,
        CASE WHEN e.status = 'completed' THEN e.missing_requirements END AS MissingRequirements,
        e.model AS Model,
        e.evaluated_at AS EvaluatedAt,
        CASE WHEN e.status = 'failed' THEN e.error END AS EvaluationError
        """;

    private const string NoEvaluationDetailColumns =
        "NULL AS Reasons, NULL AS MissingRequirements, NULL AS Model, NULL AS EvaluatedAt, NULL AS EvaluationError";

    public async Task<PagedResponse<JobListItem>> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        var tables = await GetTablesAsync(connection);

        if (!tables.Contains("jobs"))
            return new PagedResponse<JobListItem>([], 0);

        var hasEvaluation = tables.Contains("evaluation");
        var evaluationColumns = hasEvaluation ? CompletedEvaluationColumns : NoEvaluationColumns;
        var evaluationJoin = hasEvaluation ? EvaluationJoin : string.Empty;

        // shortcut: review status is always 'new' until the API creates the review table (PUT /api/jobs/{id}/review).
        var sql = $"""
            SELECT j.job_id AS Id, j.title AS Title, j.company AS Company, j.location AS Location, j.title_type AS TitleType,
                   {evaluationColumns},
                   j.linkedin_match AS LinkedInMatch, 'new' AS ReviewStatus, j.fetched_at AS FetchedAt
            FROM jobs j
            {evaluationJoin}
            ORDER BY j.fetched_at DESC, j.job_id DESC
            LIMIT @Limit OFFSET @Offset;

            SELECT COUNT(*) FROM jobs;
            """;

        var parameters = new { Limit = pageSize, Offset = (long)(page - 1) * pageSize };
        await using var results = await connection.QueryMultipleAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        var rows = await results.ReadAsync<JobListRow>();
        var totalCount = await results.ReadSingleAsync<int>();

        return new PagedResponse<JobListItem>([.. rows.Select(ToItem)], totalCount);
    }

    public async Task<JobDetail?> GetByIdAsync(long id, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        var tables = await GetTablesAsync(connection);

        if (!tables.Contains("jobs"))
            return null;

        var hasEvaluation = tables.Contains("evaluation");
        var evaluationColumns = hasEvaluation ? CompletedEvaluationColumns : NoEvaluationColumns;
        var evaluationDetailColumns = hasEvaluation ? CompletedEvaluationDetailColumns : NoEvaluationDetailColumns;
        var evaluationJoin = hasEvaluation ? EvaluationJoin : string.Empty;

        // shortcut: review fields are 'new' and NULL until the API creates the review table (PUT /api/jobs/{id}/review).
        var sql = $"""
            SELECT j.job_id AS Id, j.url AS Url, j.title AS Title, j.company AS Company, j.location AS Location,
                   j.workplace_type AS WorkplaceType, j.title_type AS TitleType, j.description AS Description,
                   j.employment_type AS EmploymentType, j.salary AS Salary, j.easy_apply AS EasyApply,
                   j.linkedin_match AS LinkedInMatch, j.search_name AS SearchName, j.fetched_at AS FetchedAt,
                   {evaluationColumns},
                   {evaluationDetailColumns},
                   'new' AS ReviewStatus, NULL AS ReviewReason, NULL AS ReviewNote
            FROM jobs j
            {evaluationJoin}
            WHERE j.job_id = @Id
            """;

        var row = await connection.QuerySingleOrDefaultAsync<JobDetailRow>(new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));

        if (row is null)
            return null;

        return ToDetail(row);
    }

    private static async Task<HashSet<string>> GetTablesAsync(DbConnection connection)
    {
        var tables = await connection.QueryAsync<string>(
            "SELECT name FROM sqlite_master WHERE type = 'table' AND name IN ('jobs', 'evaluation')");

        return [.. tables];
    }

    private static JobDetail ToDetail(JobDetailRow row) => new(
        row.Id,
        row.Url,
        row.Title,
        row.Company,
        row.Location,
        row.WorkplaceType,
        row.TitleType,
        row.Description,
        row.EmploymentType,
        row.Salary,
        row.EasyApply is null ? null : row.EasyApply != 0,
        row.LinkedInMatch,
        row.SearchName,
        ParseTimestamp(row.FetchedAt),
        ParseOptional<Verdict>(row.Verdict),
        (int?)row.EvaluationScore,
        ParseOptional<EvaluationStatus>(row.EvaluationStatus),
        ParseStringArray(row.Reasons),
        ParseStringArray(row.MissingRequirements),
        row.Model,
        row.EvaluatedAt is null ? null : ParseTimestamp(row.EvaluatedAt),
        row.EvaluationError,
        Enum.Parse<ReviewStatus>(row.ReviewStatus, ignoreCase: true),
        row.ReviewReason,
        row.ReviewNote);

    private static JobListItem ToItem(JobListRow row) => new(
        row.Id,
        row.Title,
        row.Company,
        row.Location,
        row.TitleType,
        ParseOptional<Verdict>(row.Verdict),
        (int?)row.EvaluationScore,
        ParseOptional<EvaluationStatus>(row.EvaluationStatus),
        row.LinkedInMatch,
        Enum.Parse<ReviewStatus>(row.ReviewStatus, ignoreCase: true),
        ParseTimestamp(row.FetchedAt));

    private static DateTimeOffset ParseTimestamp(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static string[]? ParseStringArray(string? json)
    {
        if (json is null)
            return null;

        return JsonSerializer.Deserialize<string[]>(json);
    }

    private static TEnum? ParseOptional<TEnum>(string? value)
        where TEnum : struct, Enum
    {
        if (value is null)
            return null;

        return Enum.Parse<TEnum>(value, ignoreCase: true);
    }

    private sealed class JobListRow
    {
        public long Id { get; init; }

        public required string Title { get; init; }

        public required string Company { get; init; }

        public required string Location { get; init; }

        public required string TitleType { get; init; }

        public string? Verdict { get; init; }

        public long? EvaluationScore { get; init; }

        public string? EvaluationStatus { get; init; }

        public string? LinkedInMatch { get; init; }

        public required string ReviewStatus { get; init; }

        public required string FetchedAt { get; init; }
    }

    private sealed class JobDetailRow
    {
        public long Id { get; init; }

        public required string Url { get; init; }

        public required string Title { get; init; }

        public required string Company { get; init; }

        public required string Location { get; init; }

        public required string WorkplaceType { get; init; }

        public required string TitleType { get; init; }

        public required string Description { get; init; }

        public string? EmploymentType { get; init; }

        public string? Salary { get; init; }

        public long? EasyApply { get; init; }

        public string? LinkedInMatch { get; init; }

        public required string SearchName { get; init; }

        public required string FetchedAt { get; init; }

        public string? Verdict { get; init; }

        public long? EvaluationScore { get; init; }

        public string? EvaluationStatus { get; init; }

        public string? Reasons { get; init; }

        public string? MissingRequirements { get; init; }

        public string? Model { get; init; }

        public string? EvaluatedAt { get; init; }

        public string? EvaluationError { get; init; }

        public required string ReviewStatus { get; init; }

        public string? ReviewReason { get; init; }

        public string? ReviewNote { get; init; }
    }
}
