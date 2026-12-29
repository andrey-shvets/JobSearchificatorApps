namespace JobSearch.Logging;

/// <summary>
/// Settings of the log files and the trace files, configuration section <c>LogFiles</c>.
/// </summary>
public sealed class LogFileOptions
{
    public const string SectionKey = "LogFiles";

    /// <summary>
    /// Folder of the files. A relative path starts at the folder of the program. Empty: no files are written.
    /// </summary>
    public string Folder { get; set; } = "logs";
}
