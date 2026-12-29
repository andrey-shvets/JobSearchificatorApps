using JobCollector.Browser;
using JobCollector.Collecting;

namespace JobCollector.Extraction;

public interface ISearchPageExtractor
{
    /// <summary>
    /// Returns the jobs on a search page, in page order.
    /// </summary>
    /// <exception cref="RunStoppedException">The page is not on LinkedIn or has no jobs.</exception>
    IReadOnlyList<JobLink> Extract(LoadedPage page);
}
