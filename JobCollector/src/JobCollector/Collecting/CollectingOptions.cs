namespace JobCollector.Collecting;

/// <summary>
/// Limits of a run, configuration section <c>Collecting</c>.
/// </summary>
public sealed class CollectingOptions
{
    public const string SectionKey = "Collecting";

    /// <summary>
    /// Number of job links handled together. Jobs that are already saved count too.
    /// </summary>
    public int BatchSize { get; set; }

    /// <summary>
    /// Number of batches after which the run ends.
    /// </summary>
    public int MaxBatches { get; set; }

    /// <summary>
    /// Shortest pause before a job page is opened. The length of each pause is random.
    /// </summary>
    public TimeSpan MinPause { get; set; }

    /// <summary>
    /// Longest pause before a job page is opened.
    /// </summary>
    public TimeSpan MaxPause { get; set; }
}
