using JobCollector.Browser;
using JobCollector.Collecting;
using Microsoft.Extensions.Options;

namespace JobCollector.Extraction;

/// <summary>
/// Reads LinkedIn's search page as it is shown without login.
/// </summary>
public sealed class LinkedInPublicSearchPageExtractor(IOptions<LinkedInPublicSelectorOptions> selectors) : ISearchPageExtractor
{
    public IReadOnlyList<JobLink> Extract(LoadedPage page)
    {
        if (!IsOnLinkedIn(page.Address))
            throw new RunStoppedException($"The search link does not lead to LinkedIn, but to {page.Address}.");

        const string CardSelectorName = nameof(LinkedInPublicSelectorOptions.JobCard);
        var reader = new PageReader(page);
        var cards = reader.FindAll(selectors.Value.JobCard);

        if (cards.Count == 0)
            throw reader.Missing(CardSelectorName);

        var externalIds = cards.Select(card => PageReader.FindExternalId(card) ?? throw reader.Missing(CardSelectorName));

        return [.. externalIds.Distinct().Select(externalId => new JobLink(externalId, $"https://www.linkedin.com/jobs/view/{externalId}/"))];
    }

    private static bool IsOnLinkedIn(Uri address) =>
        address.Host == "linkedin.com" || address.Host.EndsWith(".linkedin.com", StringComparison.Ordinal);
}
