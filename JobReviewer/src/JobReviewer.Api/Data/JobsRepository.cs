using System.Globalization;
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

    public async Task<PagedResponse<JobListItem>> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        var tables = (await connection.QueryAsync<string>(
            "SELECT name FROM sqlite_master WHERE type = 'table' AND name IN ('jobs', 'evaluation')")).ToHashSet();

        if (!tables.Contains("jobs"))
            return new PagedResponse<JobListItem>([], 0);

        var hasEvaluation = tables.Contains("evaluation");
        var evaluationColumns = hasEvaluation ? CompletedEvaluationColumns : NoEvaluationColumns;
        var evaluationJoin = hasEvaluation ? "LEFT JOIN evaluation e ON e.job_id = j.job_id" : string.Empty;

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
        DateTimeOffset.Parse(row.FetchedAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal));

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
}
