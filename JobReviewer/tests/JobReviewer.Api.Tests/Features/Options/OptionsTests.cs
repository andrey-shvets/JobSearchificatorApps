using System.Net;
using JobReviewer.Api.Tests.Infrastructure;
using RestEase;

namespace JobReviewer.Api.Tests.Features.Options;

public class OptionsTests
{
    private const string SkipReasonsKey = "Review:SkipReasons";

    private const string TitleTypesKey = "TitleTypes";

    [Test]
    public async Task GetOptions_DatabaseFileMissing_ReturnsServiceUnavailable()
    {
        var missingDatabasePath = TestDatabase.NewPath();
        await using var apiFactory = ApiFactory.Create().WithDatabase(missingDatabasePath);
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var getOptions = () => optionsClient.GetOptions();

        var exception = await getOptions.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Test]
    public async Task GetOptions_ReturnsReviewStatusesInDeclaredOrder()
    {
        await using var apiFactory = ApiFactory.Create();
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.ReviewStatuses.Should().Equal("new", "applied", "skipped");
    }

    [Test]
    public async Task GetOptions_ReturnsVerdictFiltersInDeclaredOrderThenNone()
    {
        await using var apiFactory = ApiFactory.Create();
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.VerdictFilters.Should().Equal("strong", "stretch", "weak", "skip", "none");
    }

    [Test]
    public async Task GetOptions_ReturnsSkipReasonsInConfiguredOrder()
    {
        await using var apiFactory = ApiFactory.Create()
            .WithConfiguration($"{SkipReasonsKey}:0", "Salary too low")
            .WithConfiguration($"{SkipReasonsKey}:1", "Relocation required")
            .WithConfiguration($"{SkipReasonsKey}:2", "Wrong tech stack");
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.SkipReasons.Should().Equal("Salary too low", "Relocation required", "Wrong tech stack");
    }

    [Test]
    public async Task GetOptions_NoSkipReasonsConfigured_ReturnsEmptySkipReasons()
    {
        await using var apiFactory = ApiFactory.Create();
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.SkipReasons.Should().BeEmpty();
    }

    [Test]
    public async Task GetOptions_BlankSkipReasonsConfigured_DropsThem()
    {
        await using var apiFactory = ApiFactory.Create()
            .WithConfiguration($"{SkipReasonsKey}:0", "Salary too low")
            .WithConfiguration($"{SkipReasonsKey}:1", string.Empty)
            .WithConfiguration($"{SkipReasonsKey}:2", "   ")
            .WithConfiguration($"{SkipReasonsKey}:3", "Wrong tech stack");
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.SkipReasons.Should().Equal("Salary too low", "Wrong tech stack");
    }

    [Test]
    public async Task GetOptions_SkipReasonWithSurroundingWhitespace_ReturnsItTrimmed()
    {
        await using var apiFactory = ApiFactory.Create()
            .WithConfiguration($"{SkipReasonsKey}:0", "  Salary too low \t");
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.SkipReasons.Should().Equal("Salary too low");
    }

    [Test]
    public async Task GetOptions_DuplicateSkipReasonsIgnoringCase_KeepsFirstOccurrence()
    {
        await using var apiFactory = ApiFactory.Create()
            .WithConfiguration($"{SkipReasonsKey}:0", "Salary")
            .WithConfiguration($"{SkipReasonsKey}:1", "Location")
            .WithConfiguration($"{SkipReasonsKey}:2", "salary ");
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.SkipReasons.Should().Equal("Salary", "Location");
    }

    [Test]
    public async Task GetOptions_ReturnsTitleTypeChoicesInConfiguredOrder()
    {
        await using var apiFactory = ApiFactory.Create();
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.TitleTypeChoices.Should().Equal("Software Developer", "SDET", "QA", "Other");
    }

    [Test]
    public async Task GetOptions_TitleTypeChoicesWithBlankAndDuplicateEntries_ReturnsThemCleaned()
    {
        await using var apiFactory = ApiFactory.Create()
            .WithConfiguration($"{TitleTypesKey}:0", "QA")
            .WithConfiguration($"{TitleTypesKey}:1", " ")
            .WithConfiguration($"{TitleTypesKey}:2", "qa ")
            .WithConfiguration($"{TitleTypesKey}:3", "SDET");
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.TitleTypeChoices.Should().Equal("QA", "SDET");
    }

    [Test]
    public async Task GetOptions_ReturnsTitleTypesOfJobsInConfiguredOrderThenAlphabetically()
    {
        await using var apiFactory = ApiFactory.Create()
            .WithConfiguration($"{TitleTypesKey}:0", "Software Developer")
            .WithConfiguration($"{TitleTypesKey}:1", "SDET")
            .WithConfiguration($"{TitleTypesKey}:2", "QA")
            .WithJobs(
                new JobRow(1) { TitleType = "Data Engineer" },
                new JobRow(2) { TitleType = "QA" },
                new JobRow(3) { TitleType = "Architect" },
                new JobRow(4) { TitleType = "SDET" },
                new JobRow(5) { TitleType = "QA" });
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.TitleTypes.Should().Equal("SDET", "QA", "Architect", "Data Engineer");
    }

    [Test]
    public async Task GetOptions_TitleTypesDifferingOnlyInCase_ReturnsOne()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(
            new JobRow(1) { TitleType = "qa" },
            new JobRow(2) { TitleType = "QA" });
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.TitleTypes.Should().ContainSingle().Which.Should().BeEquivalentTo("QA");
    }

    [Test]
    public async Task GetOptions_NoJobs_ReturnsEmptyTitleTypes()
    {
        await using var apiFactory = ApiFactory.Create();
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.TitleTypes.Should().BeEmpty();
    }

    [Test]
    public async Task GetOptions_ReturnsWorkplaceTypesOfJobsAlphabetically()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(
            new JobRow(1) { WorkplaceType = "Remote" },
            new JobRow(2) { WorkplaceType = "Hybrid" },
            new JobRow(3) { WorkplaceType = "On-site" },
            new JobRow(4) { WorkplaceType = "Remote" });
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.WorkplaceTypes.Should().Equal("Hybrid", "On-site", "Remote");
    }

    [Test]
    public async Task GetOptions_WorkplaceTypesDifferingOnlyInCase_ReturnsOne()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(
            new JobRow(1) { WorkplaceType = "remote" },
            new JobRow(2) { WorkplaceType = "Remote" });
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.WorkplaceTypes.Should().ContainSingle().Which.Should().BeEquivalentTo("Remote");
    }

    [Test]
    public async Task GetOptions_NoJobs_ReturnsEmptyWorkplaceTypes()
    {
        await using var apiFactory = ApiFactory.Create();
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.WorkplaceTypes.Should().BeEmpty();
    }
}
