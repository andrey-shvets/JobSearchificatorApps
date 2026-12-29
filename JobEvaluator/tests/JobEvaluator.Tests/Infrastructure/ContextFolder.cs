namespace JobEvaluator.Tests.Infrastructure;

/// <summary>
/// An empty folder for context files. It is deleted at the end of the test.
/// </summary>
public sealed class ContextFolder : IDisposable
{
    public ContextFolder()
    {
        Directory.CreateDirectory(FolderPath);
    }

    public string FolderPath { get; } = Path.Combine(AppContext.BaseDirectory, $"{Guid.NewGuid():N}");

    /// <summary>
    /// Creates a file and returns its path. <paramref name="name"/> can start with a subfolder.
    /// </summary>
    public string AddFile(string name, string content)
    {
        var filePath = Path.Combine(FolderPath, name);
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllText(filePath, content);

        return filePath;
    }

    public void Dispose() => Directory.Delete(FolderPath, recursive: true);
}
