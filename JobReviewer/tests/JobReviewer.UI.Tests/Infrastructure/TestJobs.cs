namespace JobReviewer.UI.Tests.Infrastructure;

/// <summary>
/// IDs of the jobs in <c>TestData/JobSearch.test.db</c> that cover a special case.
/// </summary>
public static class TestJobs
{
    /// <summary>All optional job fields are filled; evaluated without missing requirements.</summary>
    public const long AllFields = 1;

    /// <summary>Skipped with a reason that is not configured; evaluated with reasons and missing requirements.</summary>
    public const long Skipped = 4;

    /// <summary>The details are longer than the window.</summary>
    public const long LongDescription = 8;
}
