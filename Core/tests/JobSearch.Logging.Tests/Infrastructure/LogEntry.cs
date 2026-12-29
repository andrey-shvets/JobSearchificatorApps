using System.Text.Json;

namespace JobSearch.Logging.Tests.Infrastructure;

/// <summary>
/// One line of a log file or a trace file.
/// </summary>
public sealed record LogEntry(
    DateTimeOffset Timestamp,
    string Level,
    string RenderedMessage,
    Dictionary<string, JsonElement> Properties,
    string? TraceId = null,
    string? SpanId = null);
