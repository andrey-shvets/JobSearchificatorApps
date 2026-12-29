using JobCollector.Browser;
using JobCollector.Collecting;
using JobCollector.Extraction;

namespace JobCollector.Tests.Infrastructure;

/// <summary>
/// Replaces the browser and the extractors: one search page and the pages of its jobs. Records which pages were opened, and when.
/// </summary>
public sealed class FakeLinkedIn(TimeProvider timeProvider) : IPageLoader, ISearchPageExtractor, IJobPageExtractor
{
    public const string SearchLink = "https://www.linkedin.com/jobs/search?keywords=test";

    private IReadOnlyList<ExtractedJob> Jobs { get; set; } = [];

    private Dictionary<string, string> Redirects { get; } = [];

    private HashSet<string> BrokenPages { get; } = [];

    private Dictionary<string, Action> Actions { get; } = [];

    private List<string> OpenedLinks { get; } = [];

    /// <summary>
    /// External IDs of the opened job pages, in the order they were opened.
    /// </summary>
    public IReadOnlyList<string> OpenedJobs => [.. OpenedLinks.Where(link => link != SearchLink).Select(ExternalIdOf)];

    public bool AnyPageOpened => OpenedLinks.Count > 0;

    /// <summary>
    /// When each page was opened, the search page included.
    /// </summary>
    public List<DateTimeOffset> OpeningTimes { get; } = [];

    public static string UrlOf(string externalId) => $"https://www.linkedin.com/jobs/view/{externalId}/";

    /// <summary>
    /// Sets the jobs on the search page and forgets which pages were opened.
    /// </summary>
    public void ShowJobs(params ExtractedJob[] jobs)
    {
        Jobs = jobs;
        OpenedLinks.Clear();
        OpeningTimes.Clear();
    }

    /// <summary>
    /// Makes the link of <paramref name="job"/> lead to the page of <paramref name="shownJob"/>.
    /// </summary>
    public void Redirect(ExtractedJob job, ExtractedJob shownJob) => Redirects[job.ExternalId] = shownJob.ExternalId;

    /// <summary>
    /// Makes the page of <paramref name="job"/> unreadable.
    /// </summary>
    public void Break(ExtractedJob job) => BrokenPages.Add(job.ExternalId);

    /// <summary>
    /// Runs <paramref name="action"/> each time <paramref name="link"/> is opened.
    /// </summary>
    public void WhenOpened(string link, Action action) => Actions[link] = action;

    public Task<LoadedPage> LoadAsync(string link, CancellationToken cancellationToken)
    {
        OpenedLinks.Add(link);
        OpeningTimes.Add(timeProvider.GetUtcNow());

        if (Actions.TryGetValue(link, out var action))
            action();

        if (link == SearchLink)
            return Task.FromResult(new LoadedPage(new Uri(SearchLink), "search"));

        var externalId = ExternalIdOf(link);
        var shownExternalId = Redirects.GetValueOrDefault(externalId, externalId);

        return Task.FromResult(new LoadedPage(new Uri(UrlOf(shownExternalId)), shownExternalId));
    }

    IReadOnlyList<JobLink> ISearchPageExtractor.Extract(LoadedPage page) =>
        [.. Jobs.Select(job => new JobLink(job.ExternalId, UrlOf(job.ExternalId)))];

    ExtractedJob IJobPageExtractor.Extract(LoadedPage page)
    {
        if (BrokenPages.Contains(page.Html))
            throw new RunStoppedException("The page has no title.");

        // A redirect can lead to a job that is not on the search page.
        return Jobs.SingleOrDefault(job => job.ExternalId == page.Html) ?? TestJobs.First with { ExternalId = page.Html };
    }

    private static string ExternalIdOf(string link) => link.TrimEnd('/').Split('/')[^1];
}
