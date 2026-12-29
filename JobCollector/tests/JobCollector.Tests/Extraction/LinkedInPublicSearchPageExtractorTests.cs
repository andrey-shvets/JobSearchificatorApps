using JobCollector.Browser;
using JobCollector.Collecting;
using JobCollector.Extraction;
using JobCollector.Tests.Infrastructure;

namespace JobCollector.Tests.Extraction;

public class LinkedInPublicSearchPageExtractorTests
{
    private const string PageWithJobCard = """
        <html><body><ul><li>
          <div class="base-card job-search-card" data-entity-urn="urn:li:jobPosting:4012345678">
            <a class="base-card__full-link" href="https://pl.linkedin.com/jobs/view/software-engineer-at-acme-4012345678?position=1">Software Engineer</a>
          </div>
        </li></ul></body></html>
        """;

    [Test]
    public void Extract_SearchPage_ReturnsJobsInPageOrder()
    {
        var extractor = CollectorSettings.Get<ISearchPageExtractor>();

        var links = extractor.Extract(StoredPages.Search);

        links.Should().HaveCount(60);
        links.Select(link => link.ExternalId).Should().StartWith(["4487947634", "4444131723", "4488847403"]).And.EndWith("4506815093");
    }

    [Test]
    public void Extract_SearchPage_ReturnsLinksWithoutTrackingParameters()
    {
        var extractor = CollectorSettings.Get<ISearchPageExtractor>();

        var links = extractor.Extract(StoredPages.Search);

        links.Should().NotBeEmpty().And.OnlyContain(link => link.Url == $"https://www.linkedin.com/jobs/view/{link.ExternalId}/");
    }

    [Test]
    [Arguments("https://example.com/jobs/search")]
    [Arguments("https://notlinkedin.com/jobs/search")]
    [Arguments("https://linkedin.com.example.com/jobs/search")]
    public void Extract_PageOnOtherSite_StopsWithFinalAddress(string address) => ShouldStopWithAddress(address, PageWithJobCard);

    [Test]
    public void Extract_NoJobCards_StopsWithFinalAddress() =>
        ShouldStopWithAddress("https://www.linkedin.com/authwall", "<html><body><h1>Sign in</h1></body></html>");

    [Test]
    public void Extract_CardWithoutExternalId_StopsWithFinalAddress() =>
        ShouldStopWithAddress("https://www.linkedin.com/jobs/search", PageWithJobCard.Replace("jobPosting:4012345678", "jobPosting:none", StringComparison.Ordinal));

    [Test]
    public void Extract_LinkedInWithoutSubdomain_ReturnsJobs()
    {
        var extractor = CollectorSettings.Get<ISearchPageExtractor>();

        var links = extractor.Extract(new LoadedPage(new Uri("https://linkedin.com/jobs/search"), PageWithJobCard));

        links.Should().Equal(new JobLink("4012345678", "https://www.linkedin.com/jobs/view/4012345678/"));
    }

    private static void ShouldStopWithAddress(string address, string html)
    {
        var extractor = CollectorSettings.Get<ISearchPageExtractor>();
        var page = new LoadedPage(new Uri(address), html);

        var extract = () => extractor.Extract(page);

        extract.Should().Throw<RunStoppedException>().WithMessage($"*{address}*");
    }
}
