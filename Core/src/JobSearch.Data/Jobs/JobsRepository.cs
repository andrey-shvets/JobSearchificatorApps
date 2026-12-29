using System.Globalization;
using System.Text.Json;
using Dapper;
using JobSearch.Data.Review;

namespace JobSearch.Data.Jobs;

internal sealed class JobsRepository(SqliteConnectionFactory connectionFactory) : IJobsRepository
{
    private const string VerdictExpression = "CASE WHEN e.status = 'completed' THEN e.verdict END";

    private const string ScoreExpression = "CASE WHEN e.status = 'completed' THEN e.evaluation_score END";

    private const string ReviewStatusExpression = "COALESCE(r.status, 'new')";

    private const string EvaluationColumns = $"""
        {VerdictExpression} AS Verdict,
        {ScoreExpression} AS EvaluationScore,
        e.status AS EvaluationStatus
        """;

    private const string JobsWithRelatedTables = """
        FROM jobs j
        JOIN job_metadata m ON m.job_id = j.job_id
        LEFT JOIN evaluation e ON e.job_id = j.job_id
        LEFT JOIN review r ON r.job_id = j.job_id
        """;

    public async Task<long> AddAsync(Job job, JobMetadata metadata, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        const string InsertJobSql = """
            INSERT INTO jobs (external_id, url, title, company, location, workplace_type, description,
                              employment_type, linkedin_match, search_name, fetched_at)
            VALUES (@ExternalId, @Url, @Title, @Company, @Location, @WorkplaceType, @Description,
                    @EmploymentType, @LinkedInMatch, @SearchName, @FetchedAt)
            RETURNING job_id
            """;

        var jobParameters = new
        {
            job.ExternalId,
            job.Url,
            job.Title,
            job.Company,
            job.Location,
            job.WorkplaceType,
            job.Description,
            job.EmploymentType,
            job.LinkedInMatch,
            job.SearchName,
            FetchedAt = StoredTimestamp.Format(job.FetchedAt),
        };

        var jobId = await connection.ExecuteScalarAsync<long>(new CommandDefinition(InsertJobSql, jobParameters, transaction, cancellationToken: cancellationToken));

        const string InsertMetadataSql = "INSERT INTO job_metadata (job_id, title_type, salary) VALUES (@JobId, @TitleType, @Salary)";
        var metadataParameters = new { JobId = jobId, metadata.TitleType, metadata.Salary };
        await connection.ExecuteAsync(new CommandDefinition(InsertMetadataSql, metadataParameters, transaction, cancellationToken: cancellationToken));

        await transaction.CommitAsync(cancellationToken);

        return jobId;
    }

    public async Task<bool> ExistsAsync(string externalId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        const string ExistsSql = "SELECT EXISTS (SELECT 1 FROM jobs WHERE external_id = @ExternalId)";

        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(ExistsSql, new { ExternalId = externalId }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<string>> ExcludeSeenAsync(IReadOnlyList<string> externalIds, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        const string SavedSql = "SELECT external_id FROM jobs WHERE external_id IN @ExternalIds";
        var savedIds = await connection.QueryAsync<string>(new CommandDefinition(SavedSql, new { ExternalIds = externalIds }, cancellationToken: cancellationToken));

        return [.. externalIds.Except(savedIds)];
    }

    public async Task<PagedResponse<JobListItem>> GetPageAsync(
        JobsFilter filter, JobsOrder order, IReadOnlyList<string> titleTypeOrder, int page, int pageSize, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        var where = WhereClause(filter);

        var sql = $"""
            SELECT j.job_id AS Id, j.title AS Title, j.company AS Company, j.location AS Location, m.title_type AS TitleType,
                   {EvaluationColumns},
                   j.linkedin_match AS LinkedInMatch, {ReviewStatusExpression} AS ReviewStatus, j.fetched_at AS FetchedAt
            {JobsWithRelatedTables}
            {where}
            ORDER BY {OrderByTerms(order)}, j.fetched_at DESC, j.job_id DESC
            LIMIT @Limit OFFSET @Offset;

            SELECT COUNT(*)
            {JobsWithRelatedTables}
            {where};
            """;

        var parameters = new
        {
            filter.Title,
            filter.Verdicts,
            filter.TitleTypes,
            filter.WorkplaceTypes,
            filter.ReviewStatuses,
            FetchedFrom = ToIsoDate(filter.FetchedFrom),
            FetchedTo = ToIsoDate(filter.FetchedTo),
            VerdictOrder = JsonSerializer.Serialize(FilterChoices.Verdicts),
            ReviewStatusOrder = JsonSerializer.Serialize(FilterChoices.ReviewStatuses),
            TitleTypeOrder = JsonSerializer.Serialize(titleTypeOrder),
            Limit = pageSize,
            Offset = (long)(page - 1) * pageSize,
        };

        await using var results = await connection.QueryMultipleAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        var rows = await results.ReadAsync<JobListRow>();
        var totalCount = await results.ReadSingleAsync<int>();

        return new PagedResponse<JobListItem>([.. rows.Select(ToItem)], totalCount);
    }

    public async Task<JobDetail?> GetByIdAsync(long id, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        const string DetailSql = $"""
            SELECT j.job_id AS Id, j.external_id AS ExternalId, j.url AS Url, j.title AS Title, j.company AS Company, j.location AS Location,
                   j.workplace_type AS WorkplaceType, m.title_type AS TitleType, j.description AS Description,
                   j.employment_type AS EmploymentType, m.salary AS Salary,
                   j.linkedin_match AS LinkedInMatch, j.search_name AS SearchName, j.fetched_at AS FetchedAt,
                   {EvaluationColumns},
                   CASE WHEN e.status = 'completed' THEN e.reasons END AS Reasons,
                   CASE WHEN e.status = 'completed' THEN e.missing_requirements END AS MissingRequirements,
                   e.model AS Model,
                   e.evaluated_at AS EvaluatedAt,
                   CASE WHEN e.status = 'failed' THEN e.error END AS EvaluationError,
                   {ReviewStatusExpression} AS ReviewStatus, r.reason AS ReviewReason, r.note AS ReviewNote, r.updated_at AS ReviewUpdatedAt
            {JobsWithRelatedTables}
            WHERE j.job_id = @Id
            """;

        var row = await connection.QuerySingleOrDefaultAsync<JobDetailRow>(new CommandDefinition(DetailSql, new { Id = id }, cancellationToken: cancellationToken));

        if (row is null)
            return null;

        return ToDetail(row);
    }

    public async Task<bool> UpdateTitleTypeAsync(long id, string titleType, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        const string UpdateSql = "UPDATE job_metadata SET title_type = @TitleType WHERE job_id = @Id";
        var updatedRows = await connection.ExecuteAsync(new CommandDefinition(UpdateSql, new { Id = id, TitleType = titleType }, cancellationToken: cancellationToken));

        return updatedRows > 0;
    }

    public async Task<IReadOnlyList<string>> GetTitleTypesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        const string TitleTypesSql = "SELECT MIN(title_type) FROM job_metadata GROUP BY title_type COLLATE NOCASE ORDER BY title_type COLLATE NOCASE";
        var titleTypes = await connection.QueryAsync<string>(new CommandDefinition(TitleTypesSql, cancellationToken: cancellationToken));

        return [.. titleTypes];
    }

    public async Task<IReadOnlyList<string>> GetWorkplaceTypesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        const string WorkplaceTypesSql = "SELECT MIN(workplace_type) FROM jobs GROUP BY workplace_type COLLATE NOCASE ORDER BY workplace_type COLLATE NOCASE";
        var workplaceTypes = await connection.QueryAsync<string>(new CommandDefinition(WorkplaceTypesSql, cancellationToken: cancellationToken));

        return [.. workplaceTypes];
    }

    // Contains only fixed text; the filter values are passed as query parameters.
    private static string WhereClause(JobsFilter filter)
    {
        var conditions = new List<string>();

        if (filter.Title is not null)
            conditions.Add("instr(lower(j.title), lower(@Title)) > 0");

        if (filter.Verdicts.Count > 0)
            conditions.Add($"COALESCE({VerdictExpression}, '{FilterChoices.NoVerdict}') IN @Verdicts");

        if (filter.TitleTypes.Count > 0)
            conditions.Add("m.title_type COLLATE NOCASE IN @TitleTypes");

        if (filter.WorkplaceTypes.Count > 0)
            conditions.Add("j.workplace_type COLLATE NOCASE IN @WorkplaceTypes");

        if (filter.ReviewStatuses.Count > 0)
            conditions.Add($"{ReviewStatusExpression} IN @ReviewStatuses");

        // The first 10 characters of fetched_at are its UTC day.
        if (filter.FetchedFrom is not null)
            conditions.Add("substr(j.fetched_at, 1, 10) >= @FetchedFrom");

        if (filter.FetchedTo is not null)
            conditions.Add("substr(j.fetched_at, 1, 10) <= @FetchedTo");

        if (conditions.Count == 0)
            return string.Empty;

        return $"WHERE {string.Join(" AND ", conditions)}";
    }

    // Contains only fixed text, like the filters.
    private static string OrderByTerms(JobsOrder order)
    {
        const string TextOrder = $"COLLATE {SqliteConnectionFactory.TextCollation}";
        var direction = order.IsReversed ? "DESC" : "ASC";
        var highestFirst = order.IsReversed ? "ASC" : "DESC";

        return order.Field switch
        {
            JobSortField.FetchedAt => $"j.fetched_at {highestFirst}",
            JobSortField.Verdict => $"{PositionIn("@VerdictOrder", VerdictExpression)} {direction} NULLS LAST, {ScoreExpression} {highestFirst} NULLS LAST",
            JobSortField.Title => $"j.title {TextOrder} {direction}",
            JobSortField.Company => $"j.company {TextOrder} {direction}",
            JobSortField.Location => $"j.location {TextOrder} {direction}",
            JobSortField.TitleType => $"COALESCE({PositionIn("@TitleTypeOrder", "m.title_type")}, json_array_length(@TitleTypeOrder)) {direction}, m.title_type {TextOrder} {direction}",
            JobSortField.ReviewStatus => $"{PositionIn("@ReviewStatusOrder", ReviewStatusExpression)} {direction}",
            JobSortField.LinkedInMatch => $"j.linkedin_match {TextOrder} {direction} NULLS LAST",
            _ => throw new ArgumentOutOfRangeException(nameof(order), order.Field, "Unknown sort field."),
        };
    }

    /// <summary>
    /// SQL for the position of a value in a JSON array; null when the array does not hold it.
    /// </summary>
    private static string PositionIn(string jsonArrayParameter, string valueExpression) =>
        $"(SELECT key FROM json_each({jsonArrayParameter}) WHERE value = {valueExpression} COLLATE NOCASE)";

    private static string? ToIsoDate(DateOnly? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static JobDetail ToDetail(JobDetailRow row) => new()
    {
        Id = row.Id,
        ExternalId = row.ExternalId,
        Url = row.Url,
        Title = row.Title,
        Company = row.Company,
        Location = row.Location,
        WorkplaceType = row.WorkplaceType,
        Description = row.Description,
        EmploymentType = row.EmploymentType,
        LinkedInMatch = row.LinkedInMatch,
        SearchName = row.SearchName,
        FetchedAt = StoredTimestamp.Parse(row.FetchedAt),
        Metadata = new JobMetadata { TitleType = row.TitleType, Salary = row.Salary },
        Evaluation = ToEvaluation(row),
        Review = new ReviewDetail
        {
            Status = Enum.Parse<ReviewStatus>(row.ReviewStatus, ignoreCase: true),
            Reason = row.ReviewReason,
            Note = row.ReviewNote,
            UpdatedAt = row.ReviewUpdatedAt is null ? null : StoredTimestamp.Parse(row.ReviewUpdatedAt),
        },
    };

    private static EvaluationDetail? ToEvaluation(JobDetailRow row)
    {
        // These columns are never null in an evaluation row, so a null means that the job has none.
        if (row.EvaluationStatus is null || row.Model is null || row.EvaluatedAt is null)
            return null;

        return new EvaluationDetail
        {
            Status = Enum.Parse<EvaluationStatus>(row.EvaluationStatus, ignoreCase: true),
            Verdict = ParseOptional<Verdict>(row.Verdict),
            Score = (int?)row.EvaluationScore,
            Reasons = ParseStringArray(row.Reasons),
            MissingRequirements = ParseStringArray(row.MissingRequirements),
            Model = row.Model,
            EvaluatedAt = StoredTimestamp.Parse(row.EvaluatedAt),
            Error = row.EvaluationError,
        };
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
        StoredTimestamp.Parse(row.FetchedAt));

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

        public required string ExternalId { get; init; }

        public required string Url { get; init; }

        public required string Title { get; init; }

        public required string Company { get; init; }

        public required string Location { get; init; }

        public required string WorkplaceType { get; init; }

        public required string TitleType { get; init; }

        public required string Description { get; init; }

        public string? EmploymentType { get; init; }

        public string? Salary { get; init; }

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

        public string? ReviewUpdatedAt { get; init; }
    }
}
