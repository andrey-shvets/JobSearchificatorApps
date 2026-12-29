namespace JobSearch.Data.Jobs;

/// <summary>
/// Fields of a job that can change after it was added (<c>job_metadata</c>).
/// </summary>
public sealed record JobMetadata
{
    /// <summary>
    /// Kind of role the job title stands for, for example "SDET" or "QA". The Collector sets it, and the user can change it.
    /// </summary>
    public required string TitleType { get; init; }

    /// <summary>
    /// Salary as free text with its currency and period, for example "€70K/yr - €85K/yr". <see langword="null"/> when it is not known.
    /// </summary>
    public required string? Salary { get; init; }
}
