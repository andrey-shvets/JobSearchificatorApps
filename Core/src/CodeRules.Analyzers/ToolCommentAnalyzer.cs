using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CodeRules.Analyzers;

/// <summary>
/// Reports a comment that only controls Stryker or ReSharper.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ToolCommentAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [ToolComment];

    private static DiagnosticDescriptor ToolComment { get; } =
        Rule.Create("JSA0004", "Comment that only controls a tool", "Remove this comment and use the settings of the tool instead");

    private static Regex ToolCommand { get; } = new(@"^/[/*]\s*(Stryker|ReSharper)\s+(disable|restore)\b", RegexOptions.IgnoreCase);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(Analyze);
    }

    private static void Analyze(SyntaxTreeAnalysisContext context)
    {
        var comments = context.Tree.GetRoot(context.CancellationToken).DescendantTrivia()
            .Where(trivia => trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia));

        foreach (var comment in comments.Where(comment => ToolCommand.IsMatch(comment.ToString())))
            context.ReportDiagnostic(Diagnostic.Create(ToolComment, comment.GetLocation()));
    }
}
