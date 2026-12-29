using System.Text.Json;

namespace JobSearch.Logging.Tests.Infrastructure;

/// <summary>
/// One line of a log file.
/// </summary>
public sealed record LogEntry(DateTimeOffset Timestamp, string Level, string RenderedMessage, Dictionary<string, JsonElement> Properties);
