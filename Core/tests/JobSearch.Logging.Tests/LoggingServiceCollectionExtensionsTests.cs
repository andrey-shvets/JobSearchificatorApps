using JobSearch.Logging.Tests.Infrastructure;
using Microsoft.Extensions.Logging;

namespace JobSearch.Logging.Tests;

/// <summary>
/// What an app with the shared logging writes to its log file and to the console.
/// </summary>
public partial class LoggingServiceCollectionExtensionsTests
{
    [Test]
    public async Task Log_Message_IsWrittenAsJsonToDailyFile()
    {
        await using var app = new TestApp();
        var startedAt = DateTimeOffset.Now;

        LogJobSaved(app.Logger, "Senior SDET");
        LogJobSkipped(app.Logger, "QA Engineer");

        await Assert.That(app.FileNamesIn(app.OwnFolder)).IsEquivalentTo([app.FileNameOf(startedAt.Date)]);
        var entries = await app.StopAndReadEntriesAsync();
        await Assert.That(entries.Select(entry => entry.Level)).IsEquivalentTo(["Information", "Warning"]);
        await Assert.That(entries[0].RenderedMessage).Contains("Senior SDET");
        await Assert.That(entries[0].Properties["Title"].GetString()).IsEqualTo("Senior SDET");
        await Assert.That(entries[0].Timestamp).IsGreaterThanOrEqualTo(startedAt).And.IsLessThanOrEqualTo(DateTimeOffset.Now);
    }

    [Test]
    public async Task Log_SeveralMessages_WritesOneEntryPerLine()
    {
        await using var app = new TestApp();

        LogJobSaved(app.Logger, "First\nline break");
        LogJobSaved(app.Logger, "Second");

        var entries = await app.StopAndReadEntriesAsync();
        await Assert.That(entries).Count().IsEqualTo(2);
    }

    [Test]
    public async Task Log_Message_IsWrittenAsTextToConsole()
    {
        await using var app = new TestApp();

        LogJobSaved(app.Logger, "Senior SDET");
        LogRunFailed(app.Logger, "No cards");

        var output = TestContext.Current!.GetStandardOutput();
        var errorOutput = TestContext.Current.GetErrorOutput();
        await Assert.That(output.Split("Saved: ")).Count().IsEqualTo(2);
        await Assert.That(output).Contains("Senior SDET");
        await Assert.That(output).DoesNotContain("No cards");
        await Assert.That(errorOutput).Contains("No cards");
    }

    [Test]
    public async Task Log_MoreThanFourteenFiles_KeepsNewestOfThisApp()
    {
        const int KeptFiles = 14;
        await using var app = new TestApp();
        var today = DateTime.Today;
        var fileOfOtherApp = Path.Combine(app.OwnFolder, "other-logs-20200101.json");
        Directory.CreateDirectory(app.OwnFolder);
        await File.WriteAllTextAsync(fileOfOtherApp, string.Empty);

        for (var age = 1; age <= KeptFiles + 2; age++)
            await File.WriteAllTextAsync(Path.Combine(app.OwnFolder, app.FileNameOf(today.AddDays(-age))), string.Empty);

        LogJobSaved(app.Logger, "Senior SDET");

        var newestFiles = Enumerable.Range(0, KeptFiles).Select(age => app.FileNameOf(today.AddDays(-age)));
        await Assert.That(app.FileNamesIn(app.OwnFolder)).IsEquivalentTo(newestFiles);
        await Assert.That(File.Exists(fileOfOtherApp)).IsTrue();
    }

    [Test]
    public async Task Log_NoFolderConfigured_WritesToLogsFolderNextToProgram()
    {
        await using var app = new TestApp((TestApp.FolderSetting, null));

        LogJobSaved(app.Logger, "Senior SDET");

        await Assert.That(app.FileNamesIn(TestApp.DefaultFolder)).Count().IsEqualTo(1);
    }

    [Test]
    public async Task Log_EmptyFolder_WritesOnlyToConsole()
    {
        await using var app = new TestApp((TestApp.FolderSetting, string.Empty));

        LogJobSaved(app.Logger, "Senior SDET");

        await Assert.That(TestContext.Current!.GetStandardOutput()).Contains("Senior SDET");
        await Assert.That(app.FileNamesIn(TestApp.DefaultFolder)).IsEmpty();
        await Assert.That(app.FileNamesIn(AppContext.BaseDirectory)).IsEmpty();
    }

    [Test]
    public async Task Log_LevelBelowConfigured_IsNotWritten()
    {
        await using var app = new TestApp(("Serilog:MinimumLevel:Default", "Warning"));

        LogJobSaved(app.Logger, "Senior SDET");
        LogJobSkipped(app.Logger, "QA Engineer");

        var entries = await app.StopAndReadEntriesAsync();
        await Assert.That(entries.Select(entry => entry.Level)).IsEquivalentTo(["Warning"]);
        await Assert.That(TestContext.Current!.GetStandardOutput()).DoesNotContain("Senior SDET");
    }

    [Test]
    public async Task Log_FolderNotWritable_WritesToConsoleAndReportsProblem()
    {
        var blockedFolder = Path.Combine(AppContext.BaseDirectory, $"blocked-{Guid.NewGuid():N}");

        // A file with the name of the folder: the folder cannot be created.
        await File.WriteAllTextAsync(blockedFolder, string.Empty);

        try
        {
            await using var app = new TestApp((TestApp.FolderSetting, blockedFolder));

            LogJobSaved(app.Logger, "Senior SDET");

            await Assert.That(TestContext.Current!.GetStandardOutput()).Contains("Senior SDET");
            await Assert.That(TestContext.Current.GetErrorOutput()).Contains(Path.GetFileName(blockedFolder));
        }
        finally
        {
            File.Delete(blockedFolder);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Saved: {Title}.")]
    private static partial void LogJobSaved(ILogger logger, string title);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Skipped: {Title}.")]
    private static partial void LogJobSkipped(ILogger logger, string title);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed: {Reason}.")]
    private static partial void LogRunFailed(ILogger logger, string reason);
}
