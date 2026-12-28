using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.Sqlite;

namespace JobReviewer.Api.Data;

/// <summary>
/// Turns "database file cannot be opened", and a change of a database that is open read-only, into a 503 problem response.
/// </summary>
internal sealed class DatabaseUnavailableExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    private const int SqliteReadOnly = 8;

    private const int SqliteCannotOpen = 14;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not SqliteException sqliteException || DetailOf(sqliteException) is not { } detail)
            return false;

        httpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Title = "Database unavailable", Detail = detail, Status = StatusCodes.Status503ServiceUnavailable },
        });
    }

    private static string? DetailOf(SqliteException exception) => exception.SqliteErrorCode switch
    {
        SqliteCannotOpen => "The database file cannot be opened.",
        SqliteReadOnly => "The database is open read-only, so changes cannot be saved.",
        _ => null,
    };
}
