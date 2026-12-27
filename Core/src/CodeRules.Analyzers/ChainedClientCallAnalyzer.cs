using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CodeRules.Analyzers;

/// <summary>
/// Reports a call made directly on a new client, such as <c>factory.ClientFor&lt;T&gt;().Method()</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ChainedClientCallAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [ChainedClientCall];

    private static DiagnosticDescriptor ChainedClientCall { get; } =
        Rule.Create("JSA0003", "Call chained to a new client", "Assign the result of '{0}' to a named variable before calling '{1}'");

    private static ImmutableHashSet<string> ClientCreators { get; } = ["ClientFor", "CreateClient"];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.InvocationExpression);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var call = (InvocationExpressionSyntax)context.Node;

        if (call.Expression is not MemberAccessExpressionSyntax { Expression: InvocationExpressionSyntax previousCall, Name: var method })
            return;

        var previousMethod = MethodNameOf(previousCall);

        if (previousMethod is not null && ClientCreators.Contains(previousMethod))
            context.ReportDiagnostic(Diagnostic.Create(ChainedClientCall, method.GetLocation(), previousMethod, method.Identifier.ValueText));
    }

    private static string? MethodNameOf(InvocationExpressionSyntax call) => call.Expression switch
    {
        MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
        SimpleNameSyntax name => name.Identifier.ValueText,
        _ => null,
    };
}
