using System.Security.Cryptography;
using System.Text.Json;

namespace JobEvaluator.Context;

/// <summary>
/// The user's files that are used to judge every job.
/// </summary>
public sealed class EvaluationContext(IReadOnlyList<ContextFile> files)
{
    /// <summary>
    /// The files, sorted by name.
    /// </summary>
    public IReadOnlyList<ContextFile> Files { get; } = files;

    /// <summary>
    /// Hash of the names and contents of all files.
    /// </summary>
    public string InputHash { get; } = HashOf(files);

    // JSON keeps names and contents apart: text moved from one to the other changes the hash.
    private static string HashOf(IReadOnlyList<ContextFile> files) => Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(files)));
}
