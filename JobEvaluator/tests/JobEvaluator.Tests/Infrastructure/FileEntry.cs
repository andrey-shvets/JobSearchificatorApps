using System.Text.Json;

namespace JobEvaluator.Tests.Infrastructure;

/// <summary>
/// One line of a log file or a trace file.
/// </summary>
public sealed record FileEntry(
    string Level,
    string RenderedMessage,
    Dictionary<string, JsonElement> Properties,
    string? TraceId = null,
    string? SpanId = null,
    string? Exception = null)
{
    /// <summary>
    /// The span ID of the parent in a trace file, or null for the first entry of a trace.
    /// </summary>
    public string? ParentSpanId => Properties.TryGetValue("ParentSpanId", out var parentSpanId) ? parentSpanId.GetString() : null;

    /// <summary>
    /// Reads the only file in <paramref name="folder"/> with <paramref name="content"/>, "logs" or "traces".
    /// </summary>
    public static async Task<FileEntry[]> ReadAllAsync(string folder, string content)
    {
        var filePath = Directory.GetFiles(folder, $"JobEvaluator-{content}-*.json").Single();
        var lines = await File.ReadAllLinesAsync(filePath);

        return [.. lines.Select(line => JsonSerializer.Deserialize<FileEntry>(line)!)];
    }
}
