using JobEvaluator.Evaluating;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobEvaluator.Context;

/// <summary>
/// Reads the Evaluation Context from the folder in the settings.
/// </summary>
public sealed partial class EvaluationContextReader(IOptions<EvaluationContextOptions> options, ILogger<EvaluationContextReader> logger)
{
    private const string FolderSetting = $"{EvaluationContextOptions.SectionKey}:{nameof(EvaluationContextOptions.Folder)}";

    private static string[] SupportedExtensions { get; } = [".md", ".txt"];

    /// <summary>
    /// Reads all <c>.md</c> and <c>.txt</c> files directly in the folder. Other files and files without text are skipped with a warning.
    /// </summary>
    /// <exception cref="RunStoppedException">The folder is not set, does not exist, cannot be read or has no usable file. The message names the setting.</exception>
    public async Task<EvaluationContext> ReadAsync(CancellationToken cancellationToken)
    {
        var folder = options.Value.Folder;

        if (string.IsNullOrWhiteSpace(folder))
            throw new RunStoppedException($"The setting '{FolderSetting}' must not be empty.");

        if (!Directory.Exists(folder))
            throw new RunStoppedException($"The folder in the setting '{FolderSetting}' does not exist: {folder}");

        var files = await ReadFilesAsync(folder, cancellationToken);

        if (files.Count == 0)
            throw new RunStoppedException($"The folder in the setting '{FolderSetting}' has no .md or .txt file with text: {folder}");

        return new EvaluationContext(files);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Skipped: {FileName} is not an .md or .txt file.")]
    private static partial void LogOtherFile(ILogger logger, string fileName);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Skipped: {FileName} has no text.")]
    private static partial void LogEmptyFile(ILogger logger, string fileName);

    private async Task<IReadOnlyList<ContextFile>> ReadFilesAsync(string folder, CancellationToken cancellationToken)
    {
        try
        {
            var files = new List<ContextFile>();

            foreach (var file in new DirectoryInfo(folder).GetFiles().OrderBy(file => file.Name, StringComparer.Ordinal))
            {
                if (await ReadFileAsync(file, cancellationToken) is { } contextFile)
                    files.Add(contextFile);
            }

            return files;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new RunStoppedException($"The folder in the setting '{FolderSetting}' cannot be read: {exception.Message}");
        }
    }

    /// <summary>
    /// Returns <see langword="null"/> when the file is skipped.
    /// </summary>
    private async Task<ContextFile?> ReadFileAsync(FileInfo file, CancellationToken cancellationToken)
    {
        if (!SupportedExtensions.Contains(file.Extension, StringComparer.OrdinalIgnoreCase))
        {
            LogOtherFile(logger, file.Name);
            return null;
        }

        var content = await File.ReadAllTextAsync(file.FullName, cancellationToken);

        if (string.IsNullOrWhiteSpace(content))
        {
            LogEmptyFile(logger, file.Name);
            return null;
        }

        return new ContextFile(file.Name, content);
    }
}
