using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CodeRules.Analyzers;

/// <summary>
/// Reports a statement that spans several lines and is followed by another statement without an empty line between them.
/// A statement that ends in a brace is left to SA1513.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EmptyLineAfterStatementAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [EmptyLineAfterStatement];

    private static DiagnosticDescriptor EmptyLineAfterStatement { get; } =
        Rule.Create("JSA0002", "No empty line after a statement on several lines", "Add an empty line after a statement that spans several lines");

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.Block, SyntaxKind.SwitchSection, SyntaxKind.CompilationUnit);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var statements = StatementsOf(context.Node);
        var text = context.Node.SyntaxTree.GetText(context.CancellationToken);

        foreach (var statement in statements.Take(statements.Length - 1))
        {
            var lastToken = statement.GetLastToken();
            var lines = text.Lines.GetLinePositionSpan(statement.Span);
            var isOnOneLine = lines.Start.Line == lines.End.Line;

            if (isOnOneLine || lastToken.IsKind(SyntaxKind.CloseBraceToken))
                continue;

            var nextLine = text.Lines[lines.End.Line + 1].ToString();

            if (!string.IsNullOrWhiteSpace(nextLine))
                context.ReportDiagnostic(Diagnostic.Create(EmptyLineAfterStatement, lastToken.GetLocation()));
        }
    }

    private static StatementSyntax[] StatementsOf(SyntaxNode node) => node switch
    {
        BlockSyntax block => [.. block.Statements],
        SwitchSectionSyntax section => [.. section.Statements],
        CompilationUnitSyntax file => [.. file.Members.OfType<GlobalStatementSyntax>().Select(member => member.Statement)],
        _ => [],
    };
}
