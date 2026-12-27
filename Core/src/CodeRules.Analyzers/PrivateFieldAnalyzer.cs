using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace CodeRules.Analyzers;

/// <summary>
/// Reports a private field that a property can replace: every one except constants and fields passed by <c>ref</c> or <c>out</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PrivateFieldAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [PrivateField];

    private static DiagnosticDescriptor PrivateField { get; } =
        Rule.Create("JSA0005", "Private field instead of a property", "Replace the private field '{0}' with a property");

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolStartAction(Analyze, SymbolKind.NamedType);
    }

    private static void Analyze(SymbolStartAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        var privateFields = type.GetMembers().OfType<IFieldSymbol>().Where(IsWrittenPrivateField).ToArray();

        if (privateFields.Length == 0)
            return;

        var fieldsPassedByRef = new ConcurrentDictionary<ISymbol, bool>(SymbolEqualityComparer.Default);

        context.RegisterOperationAction(
            operationContext =>
            {
                var reference = (IFieldReferenceOperation)operationContext.Operation;

                if (IsPassedByRef(reference))
                    fieldsPassedByRef.TryAdd(reference.Field.OriginalDefinition, true);
            },
            OperationKind.FieldReference);

        context.RegisterSymbolEndAction(endContext =>
        {
            foreach (var field in privateFields.Where(field => !fieldsPassedByRef.ContainsKey(field)))
                endContext.ReportDiagnostic(Diagnostic.Create(PrivateField, field.Locations[0], field.Name));
        });
    }

    private static bool IsWrittenPrivateField(IFieldSymbol field) =>
        field is { DeclaredAccessibility: Accessibility.Private, IsConst: false, IsImplicitlyDeclared: false };

    private static bool IsPassedByRef(IFieldReferenceOperation reference)
    {
        if (reference.Parent is IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out })
            return true;

        return reference.Syntax.Parent is RefExpressionSyntax;
    }
}
