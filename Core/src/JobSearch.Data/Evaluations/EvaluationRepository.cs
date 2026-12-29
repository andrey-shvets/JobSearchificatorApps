using System.Text.Json;
using Dapper;
using JobSearch.Data.Jobs;

namespace JobSearch.Data.Evaluations;

internal sealed class EvaluationRepository(SqliteConnectionFactory connectionFactory) : IEvaluationRepository
{
    public async Task<IReadOnlyList<long>> GetWaitingJobIdsAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        const string WaitingSql = """
            SELECT job_id FROM jobs
            WHERE job_id NOT IN (SELECT job_id FROM evaluation WHERE status = 'completed')
            ORDER BY job_id
            """;

        var jobIds = await connection.QueryAsync<long>(new CommandDefinition(WaitingSql, cancellationToken: cancellationToken));

        return [.. jobIds];
    }

    public async Task<Evaluation?> GetAsync(long jobId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        const string EvaluationSql = """
            SELECT job_id AS JobId, evaluation_score AS Score, verdict AS Verdict, reasons AS Reasons, missing_requirements AS MissingRequirements,
                   raw_response AS RawResponse, backend AS Backend, model AS Model, input_hash AS InputHash, status AS Status, error AS Error,
                   evaluated_at AS EvaluatedAt
            FROM evaluation
            WHERE job_id = @JobId
            """;

        var row = await connection.QuerySingleOrDefaultAsync<EvaluationRow>(
            new CommandDefinition(EvaluationSql, new { JobId = jobId }, cancellationToken: cancellationToken));

        if (row is null)
            return null;

        return ToEvaluation(row);
    }

    public async Task SaveAsync(Evaluation evaluation, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        // Another run may have completed the job in the meantime, so only a failed evaluation is replaced.
        const string SaveSql = """
            INSERT INTO evaluation (job_id, evaluation_score, verdict, reasons, missing_requirements, raw_response,
                                    backend, model, input_hash, status, error, evaluated_at)
            VALUES (@JobId, @Score, @Verdict, @Reasons, @MissingRequirements, @RawResponse,
                    @Backend, @Model, @InputHash, @Status, @Error, @EvaluatedAt)
            ON CONFLICT (job_id) DO UPDATE SET
                evaluation_score = excluded.evaluation_score,
                verdict = excluded.verdict,
                reasons = excluded.reasons,
                missing_requirements = excluded.missing_requirements,
                raw_response = excluded.raw_response,
                backend = excluded.backend,
                model = excluded.model,
                input_hash = excluded.input_hash,
                status = excluded.status,
                error = excluded.error,
                evaluated_at = excluded.evaluated_at
            WHERE evaluation.status = 'failed'
            """;

        await connection.ExecuteAsync(new CommandDefinition(SaveSql, ToRow(evaluation), cancellationToken: cancellationToken));
    }

    private static EvaluationRow ToRow(Evaluation evaluation)
    {
        var completed = evaluation as CompletedEvaluation;
        var failed = evaluation as FailedEvaluation;

        return new EvaluationRow
        {
            JobId = evaluation.JobId,
            Score = completed?.Score,
            Verdict = completed is null ? null : StoredNameOf(completed.Verdict),
            Reasons = completed is null ? null : JsonSerializer.Serialize(completed.Reasons),
            MissingRequirements = completed is null ? null : JsonSerializer.Serialize(completed.MissingRequirements),
            RawResponse = completed?.RawResponse,
            Backend = evaluation.Backend,
            Model = evaluation.Model,
            InputHash = evaluation.InputHash,
            Status = StoredNameOf(completed is null ? EvaluationStatus.Failed : EvaluationStatus.Completed),
            Error = failed?.Error,
            EvaluatedAt = StoredTimestamp.Format(evaluation.EvaluatedAt),
        };
    }

    private static Evaluation ToEvaluation(EvaluationRow row)
    {
        if (Enum.Parse<EvaluationStatus>(row.Status, ignoreCase: true) == EvaluationStatus.Failed)
        {
            return new FailedEvaluation
            {
                JobId = row.JobId,
                Backend = row.Backend,
                Model = row.Model,
                InputHash = row.InputHash,
                EvaluatedAt = StoredTimestamp.Parse(row.EvaluatedAt),
                Error = row.Error!,
            };
        }

        return new CompletedEvaluation
        {
            JobId = row.JobId,
            Backend = row.Backend,
            Model = row.Model,
            InputHash = row.InputHash,
            EvaluatedAt = StoredTimestamp.Parse(row.EvaluatedAt),
            Score = (int)row.Score!.Value,
            Verdict = Enum.Parse<Verdict>(row.Verdict!, ignoreCase: true),
            Reasons = JsonSerializer.Deserialize<string[]>(row.Reasons!)!,
            MissingRequirements = JsonSerializer.Deserialize<string[]>(row.MissingRequirements!)!,
            RawResponse = row.RawResponse!,
        };
    }

    private static string StoredNameOf<TEnum>(TEnum value)
        where TEnum : struct, Enum => JsonNamingPolicy.CamelCase.ConvertName(value.ToString());

    /// <summary>
    /// A row of <c>evaluation</c>. The result columns are null in a failed evaluation, and <see cref="Error"/> is null in a completed one.
    /// </summary>
    private sealed class EvaluationRow
    {
        public required long JobId { get; init; }

        public required long? Score { get; init; }

        public required string? Verdict { get; init; }

        public required string? Reasons { get; init; }

        public required string? MissingRequirements { get; init; }

        public required string? RawResponse { get; init; }

        public required string Backend { get; init; }

        public required string Model { get; init; }

        public required string InputHash { get; init; }

        public required string Status { get; init; }

        public required string? Error { get; init; }

        public required string EvaluatedAt { get; init; }
    }
}
