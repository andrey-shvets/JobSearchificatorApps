using Microsoft.CodeAnalysis;

namespace CodeRules.Analyzers;

/// <summary>
/// Creates the descriptions of the rules, so that all of them are warnings of one category.
/// </summary>
internal static class Rule
{
    public static DiagnosticDescriptor Create(string id, string title, string message) =>
        new(id, title, message, "CodeRules", DiagnosticSeverity.Warning, isEnabledByDefault: true);
}
