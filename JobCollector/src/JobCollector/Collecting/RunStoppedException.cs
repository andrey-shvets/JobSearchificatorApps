namespace JobCollector.Collecting;

/// <summary>
/// Stops the run: a page or a setting is not what the Collector needs. The message is shown to the user.
/// </summary>
public sealed class RunStoppedException(string message) : Exception(message);
