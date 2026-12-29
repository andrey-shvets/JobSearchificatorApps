using JobCollector.Browser;
using JobCollector.Collecting;

namespace JobCollector.Extraction;

public interface IJobPageExtractor
{
    /// <summary>
    /// Returns the job shown on a job page.
    /// </summary>
    /// <exception cref="RunStoppedException">A required field is missing.</exception>
    ExtractedJob Extract(LoadedPage page);
}
