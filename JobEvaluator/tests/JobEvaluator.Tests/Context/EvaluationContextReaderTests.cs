using JobEvaluator.Context;
using JobEvaluator.Evaluating;
using JobEvaluator.Tests.Infrastructure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using TUnit.Assertions.Enums;

namespace JobEvaluator.Tests.Context;

public class EvaluationContextReaderTests
{
    private const string FolderSetting = "EvaluationContext:Folder";

    private FakeLogger<EvaluationContextReader> Logger { get; } = new();

    [Test]
    public async Task Read_TextAndMarkdownFiles_ReturnsNamesAndContentsSortedByName()
    {
        using var folder = new ContextFolder();
        folder.AddFile("wishes.txt", "Remote,\nno travel");
        folder.AddFile("notes.MD", "Zażółć");
        folder.AddFile("cv.md", "# CV");

        var context = await ReadAsync(folder.FolderPath);

        ContextFile[] expectedFiles = [new("cv.md", "# CV"), new("notes.MD", "Zażółć"), new("wishes.txt", "Remote,\nno travel")];
        await Assert.That(context.Files).IsEquivalentTo(expectedFiles, CollectionOrdering.Matching);
        await Assert.That(Logger.Collector.GetSnapshot().Any(record => record.Level >= LogLevel.Warning)).IsFalse();
    }

    [Test]
    public async Task Read_OtherAndEmptyFiles_SkipsThemWithWarning()
    {
        using var folder = new ContextFolder();
        folder.AddFile("cv.md", "# CV");
        folder.AddFile("cv.pdf", "PDF");
        folder.AddFile("empty.md", string.Empty);
        folder.AddFile("spaces.txt", " \n ");

        var context = await ReadAsync(folder.FolderPath);

        var warnings = Logger.Collector.GetSnapshot().Where(record => record.Level == LogLevel.Warning).Select(record => record.Message).ToArray();
        ContextFile[] expectedFiles = [new("cv.md", "# CV")];
        await Assert.That(context.Files).IsEquivalentTo(expectedFiles);
        await Assert.That(warnings).Count().IsEqualTo(3);
        await Assert.That(warnings.Count(warning => warning.Contains("cv.pdf", StringComparison.Ordinal))).IsEqualTo(1);
        await Assert.That(warnings.Count(warning => warning.Contains("empty.md", StringComparison.Ordinal))).IsEqualTo(1);
        await Assert.That(warnings.Count(warning => warning.Contains("spaces.txt", StringComparison.Ordinal))).IsEqualTo(1);
    }

    [Test]
    public async Task Read_FileInSubfolder_IsNotRead()
    {
        using var folder = new ContextFolder();
        folder.AddFile("cv.md", "# CV");
        folder.AddFile(Path.Combine("old", "cv-old.md"), "# Old CV");

        var context = await ReadAsync(folder.FolderPath);

        ContextFile[] expectedFiles = [new("cv.md", "# CV")];
        await Assert.That(context.Files).IsEquivalentTo(expectedFiles);
    }

    [Test]
    [Arguments("")]
    [Arguments(" ")]
    [Arguments("missing-context-folder")]
    public async Task Read_FolderNotSetOrMissing_StopsAndNamesSetting(string folderPath)
    {
        var exception = await Assert.That(() => ReadAsync(folderPath)).Throws<RunStoppedException>();

        await Assert.That(exception!.Message).Contains(FolderSetting);
    }

    [Test]
    [Arguments(null, "")]
    [Arguments("empty.md", "")]
    [Arguments("cv.pdf", "PDF")]
    public async Task Read_FolderWithoutUsableFile_StopsAndNamesSetting(string? fileName, string content)
    {
        using var folder = new ContextFolder();

        if (fileName is not null)
            folder.AddFile(fileName, content);

        var exception = await Assert.That(() => ReadAsync(folder.FolderPath)).Throws<RunStoppedException>();

        await Assert.That(exception!.Message).Contains(FolderSetting);
    }

    [Test]
    public async Task Read_FileCannotBeRead_StopsAndNamesSetting()
    {
        using var folder = new ContextFolder();
        var filePath = folder.AddFile("cv.md", "# CV");
        await using var openFile = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.None);

        var exception = await Assert.That(() => ReadAsync(folder.FolderPath)).Throws<RunStoppedException>();

        await Assert.That(exception!.Message).Contains(FolderSetting);
    }

    // Windows lists cv.md first, so the test fails without the sorting.
    [Test]
    public async Task Read_NamesWithDifferentLetterCase_SortsUpperCaseFirst()
    {
        using var folder = new ContextFolder();
        folder.AddFile("cv.md", "# CV");
        folder.AddFile("Wishes.txt", "Remote");

        var context = await ReadAsync(folder.FolderPath);

        await Assert.That(context.Files.Select(file => file.Name)).IsEquivalentTo(["Wishes.txt", "cv.md"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Read_FileCannotBeRead_StopsAndNamesProblemAndFile()
    {
        using var folder = new ContextFolder();
        var filePath = folder.AddFile("cv.md", "# CV");
        await using var openFile = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.None);

        var exception = await Assert.That(() => ReadAsync(folder.FolderPath)).Throws<RunStoppedException>();

        await Assert.That(exception!.Message).Contains("cannot be read");
        await Assert.That(exception.Message).Contains("cv.md");
    }

    private Task<EvaluationContext> ReadAsync(string folderPath)
    {
        var options = Options.Create(new EvaluationContextOptions { Folder = folderPath });

        return new EvaluationContextReader(options, Logger).ReadAsync(CancellationToken.None);
    }
}
