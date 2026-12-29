namespace JobEvaluator.Context;

/// <summary>
/// Where the Evaluation Context is, configuration section <c>EvaluationContext</c>.
/// </summary>
public sealed class EvaluationContextOptions
{
    public const string SectionKey = "EvaluationContext";

    /// <summary>
    /// Folder with the <c>.md</c> and <c>.txt</c> files. Its subfolders are not read.
    /// </summary>
    public string Folder { get; set; } = string.Empty;
}
