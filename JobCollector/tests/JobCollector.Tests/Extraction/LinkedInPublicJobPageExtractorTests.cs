using JobCollector.Browser;
using JobCollector.Collecting;
using JobCollector.Extraction;
using JobCollector.Tests.Infrastructure;

namespace JobCollector.Tests.Extraction;

public class LinkedInPublicJobPageExtractorTests
{
    private static Uri Address { get; } = new("https://linkedin.com/jobs/view/software-engineer-at-acme-4012345678");

    [Test]
    [Arguments("4487947634", ".Net Developer with Azure", "EY", "Katowice, Śląskie, Poland")]
    [Arguments("4444131723", "Senior Software Engineer (.NET)", "Alarm.com", "Cracow, Małopolskie, Poland")]
    [Arguments("4488847403", "Software Engineer (C#/.NET)", "SimCorp", "Warsaw, Mazowieckie, Poland")]
    public void Extract_JobPage_ReturnsAllFields(string externalId, string title, string company, string location)
    {
        var extractor = CollectorSettings.Get<IJobPageExtractor>();

        var job = extractor.Extract(StoredPages.Job(externalId));

        job.Should().Be(new ExtractedJob
        {
            ExternalId = externalId,
            Title = title,
            Company = company,
            Location = location,
            Description = StoredPages.DescriptionOf(externalId),
            EmploymentType = "Full-time",
            WorkplaceType = null,
            Salary = null,
        });
    }

    [Test]
    public void Extract_Description_KeepsLineBreaksAndListItems()
    {
        var extractor = CollectorSettings.Get<IJobPageExtractor>();
        const string Description = """
            <strong>About us<br><br></strong>We build
              software.<br>Join us!<br><br><br><p>You will:</p><ul><li>write <em>C#</em></li><li>review code</li></ul><p>Apply now.</p>
            """;

        var job = extractor.Extract(new LoadedPage(Address, JobPageHtml.WithDescription(Description)));

        job.Description.Should().Be("About us\n\nWe build software.\nJoin us!\n\nYou will:\n\n- write C#\n- review code\n\nApply now.");
    }

    [Test]
    [Arguments("p", "Before\n\nInside\n\nAfter")]
    [Arguments("ul", "Before\n\nInside\n\nAfter")]
    [Arguments("ol", "Before\n\nInside\n\nAfter")]
    [Arguments("h1", "Before\n\nInside\n\nAfter")]
    [Arguments("h2", "Before\n\nInside\n\nAfter")]
    [Arguments("h3", "Before\n\nInside\n\nAfter")]
    [Arguments("h4", "Before\n\nInside\n\nAfter")]
    [Arguments("h5", "Before\n\nInside\n\nAfter")]
    [Arguments("h6", "Before\n\nInside\n\nAfter")]
    [Arguments("div", "Before\nInside\nAfter")]
    [Arguments("span", "BeforeInsideAfter")]
    public void Extract_DescriptionWithElement_SeparatesOnlyBlocks(string element, string expectedDescription)
    {
        var extractor = CollectorSettings.Get<IJobPageExtractor>();
        var description = $"Before<{element}>Inside</{element}>After";

        var job = extractor.Extract(new LoadedPage(Address, JobPageHtml.WithDescription(description)));

        job.Description.Should().Be(expectedDescription);
    }

    [Test]
    [Arguments(nameof(LinkedInPublicSelectorOptions.ExternalId))]
    [Arguments(nameof(LinkedInPublicSelectorOptions.Title))]
    [Arguments(nameof(LinkedInPublicSelectorOptions.Company))]
    [Arguments(nameof(LinkedInPublicSelectorOptions.Location))]
    [Arguments(nameof(LinkedInPublicSelectorOptions.Description))]
    public void Extract_RequiredFieldMissing_StopsWithSelector(string field)
    {
        var extractor = CollectorSettings.Get<IJobPageExtractor>();
        var page = new LoadedPage(Address, JobPageHtml.Without(field));

        var extract = () => extractor.Extract(page);

        extract.Should().Throw<RunStoppedException>().WithMessage($"*{Address}*")
            .Which.Message.Should().Contain($"{LinkedInPublicSelectorOptions.SectionKey}:{field}");
    }

    [Test]
    public void Extract_NoEmploymentType_ReturnsNull()
    {
        var extractor = CollectorSettings.Get<IJobPageExtractor>();
        var page = new LoadedPage(Address, JobPageHtml.Without(nameof(LinkedInPublicSelectorOptions.EmploymentType)));

        var job = extractor.Extract(page);

        job.Should().Be(new ExtractedJob
        {
            ExternalId = "4012345678",
            Title = "Software Engineer",
            Company = "Acme",
            Location = "Warsaw, Mazowieckie, Poland",
            Description = "We build software.",
            EmploymentType = null,
            WorkplaceType = null,
            Salary = null,
        });
    }
}
