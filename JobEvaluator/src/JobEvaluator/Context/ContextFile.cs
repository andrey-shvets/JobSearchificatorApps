namespace JobEvaluator.Context;

/// <summary>
/// One file of the Evaluation Context.
/// </summary>
/// <param name="Name">File name with extension, without the folder.</param>
/// <param name="Content">Text of the file.</param>
public sealed record ContextFile(string Name, string Content);
