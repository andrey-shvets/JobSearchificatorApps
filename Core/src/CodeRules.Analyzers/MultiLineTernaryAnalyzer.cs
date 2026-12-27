using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CodeRules.Analyzers;

/// <summary>
/// Reports a conditional expression (<c>a ? b : c</c>) that spans several lines.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MultiLineTernaryAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [MultiLineTernary];

    private static DiagnosticDescriptor MultiLineTernary { get; } =
        Rule.Create("JSA0001", "Conditional expression on several lines", "Use 'if' and 'return' instead of a conditional expression on several lines");

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.ConditionalExpression);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var location = context.Node.GetLocation();
        var lines = location.GetLineSpan();

        if (lines.StartLinePosition.Line != lines.EndLinePosition.Line)
            context.ReportDiagnostic(Diagnostic.Create(MultiLineTernary, location));
    }
}
