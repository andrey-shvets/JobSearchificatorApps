using System.Globalization;
using System.Text.Json;
using Dapper;
using JobReviewer.Api.Features.Review;

namespace JobReviewer.Api.Data;

internal sealed class ReviewRepository(SqliteConnectionFactory connectionFactory) : IReviewRepository
{
    public async Task<bool> UpsertAsync(
        long jobId, ReviewStatus? status, string? reason, string? note, DateTimeOffset updatedAt, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        // Inserts only when the job exists, so zero changed rows means "job not found".
        const string UpsertSql = """
            INSERT INTO review (job_id, status, reason, note, updated_at)
            SELECT @JobId, COALESCE(@Status, @StatusOfNewReview), @Reason, NULLIF(@Note, ''), @UpdatedAt
            WHERE EXISTS (SELECT 1 FROM jobs WHERE job_id = @JobId)
            ON CONFLICT (job_id) DO UPDATE SET
                status = COALESCE(@Status, status),
                reason = CASE WHEN @Status IS NULL THEN reason ELSE @Reason END,
                note = CASE WHEN @Note IS NULL THEN note ELSE NULLIF(@Note, '') END,
                updated_at = excluded.updated_at
            """;

        var parameters = new
        {
            JobId = jobId,
            Status = status is { } newStatus ? StoredNameOf(newStatus) : null,
            StatusOfNewReview = StoredNameOf(ReviewStatus.New),
            Reason = reason,
            Note = note,
            UpdatedAt = updatedAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
        };

        var changedRows = await connection.ExecuteAsync(new CommandDefinition(UpsertSql, parameters, cancellationToken: cancellationToken));

        return changedRows > 0;
    }

    private static string StoredNameOf(ReviewStatus status) => JsonNamingPolicy.CamelCase.ConvertName(status.ToString());
}
