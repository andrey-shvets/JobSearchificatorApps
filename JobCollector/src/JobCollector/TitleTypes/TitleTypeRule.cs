namespace JobCollector.TitleTypes;

/// <summary>
/// Gives a title type to the job titles that match a pattern.
/// </summary>
public sealed class TitleTypeRule
{
    /// <summary>
    /// Title type of the matching jobs.
    /// </summary>
    public string TitleType { get; set; } = string.Empty;

    /// <summary>
    /// Regular expression for the job title, ignoring letter case.
    /// </summary>
    public string Pattern { get; set; } = string.Empty;
}
