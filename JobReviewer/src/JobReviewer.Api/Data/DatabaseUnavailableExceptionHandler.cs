using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.Sqlite;

namespace JobReviewer.Api.Data;

/// <summary>
/// Turns "database file cannot be opened" into a 503 problem response.
/// </summary>
internal sealed class DatabaseUnavailableExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    private const int SqliteCannotOpen = 14;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not SqliteException { SqliteErrorCode: SqliteCannotOpen })
            return false;

        httpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Title = "Database unavailable", Detail = "The database file cannot be opened.", Status = StatusCodes.Status503ServiceUnavailable },
        });
    }
}
