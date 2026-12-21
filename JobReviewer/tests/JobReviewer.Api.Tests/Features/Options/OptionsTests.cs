using JobReviewer.Api.Tests.Infrastructure;

namespace JobReviewer.Api.Tests.Features.Options;

public class OptionsTests
{
    private const string SkipReasonsKey = "Review:SkipReasons";

    [Test]
    public async Task GetOptions_ReturnsReviewStatusesInDeclaredOrder()
    {
        await using var apiFactory = ApiFactory.Create();
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.ReviewStatuses.Should().Equal("new", "applied", "skipped");
    }

    [Test]
    public async Task GetOptions_ReturnsVerdictsInDeclaredOrder()
    {
        await using var apiFactory = ApiFactory.Create();
        var optionsClient = apiFactory.ClientFor<IOptionsApi>();

        var options = await optionsClient.GetOptions();

        options.Verdicts.Should().Equal("match", "maybe", "no");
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
}
