using System.Reflection;
using System.Reflection.Emit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace JobSearch.Logging.Tests;

public class AppLogTests
{
    [Test]
    public async Task LogAppStarted_VersionWithCommit_LogsNameAndVersionWithoutCommit()
    {
        var logger = new FakeLogger();
        var versionConstructor = typeof(AssemblyInformationalVersionAttribute).GetConstructor([typeof(string)])!;
        var versionAttribute = new CustomAttributeBuilder(versionConstructor, ["1.2.3+abc123"]);
        var app = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("TestApp"), AssemblyBuilderAccess.Run, [versionAttribute]);

        logger.LogAppStarted(app);

        await Assert.That(logger.LatestRecord.Message).IsEqualTo("TestApp 1.2.3 started.");
        await Assert.That(logger.LatestRecord.Level).IsEqualTo(LogLevel.Information);
    }
}
