using System.Reflection;
using System.Text.Json;
using JobReviewer.Api.Tests.Infrastructure;

namespace JobReviewer.Api.Tests.Features.Version;

public class VersionTests
{
    [Test]
    public async Task GetVersion_ReturnsVersionOfBuild()
    {
        await using var apiFactory = ApiFactory.Create();
        var versionClient = apiFactory.ClientFor<IVersionApi>();
        var versionWithCommit = typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        var versionOfBuild = versionWithCommit.Split('+')[0];

        var response = await versionClient.GetVersion();

        response.Version.Should().Be(versionOfBuild);
        response.Version.Should().StartWith($"{ReadMajorAndMinorVersion()}.");
    }

    private static string ReadMajorAndMinorVersion()
    {
        var versionFilePath = Path.Combine(AppContext.BaseDirectory, "version.json");
        using var versionFile = JsonDocument.Parse(File.ReadAllText(versionFilePath));

        return versionFile.RootElement.GetProperty("version").GetString()!;
    }
}
