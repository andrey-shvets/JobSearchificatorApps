namespace JobEvaluator.Evaluating;

/// <summary>
/// Stops the run: a setting, the Evaluation Context or the database is not what the Evaluator needs. The message is shown to the user.
/// </summary>
public sealed class RunStoppedException(string message) : Exception(message);
