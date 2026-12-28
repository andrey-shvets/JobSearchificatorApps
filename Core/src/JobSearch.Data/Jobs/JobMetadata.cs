namespace JobSearch.Data.Jobs;

/// <summary>
/// Fields of a job that can change after it was added (<c>job_metadata</c>).
/// </summary>
public sealed record JobMetadata
{
    /// <summary>
    /// Title classification.
    /// </summary>
    public required string TitleType { get; init; }

    /// <summary>
    /// Salary as free text, if known.
    /// </summary>
    public required string? Salary { get; init; }
}
