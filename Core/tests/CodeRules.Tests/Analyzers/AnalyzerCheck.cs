using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace CodeRules.Tests.Analyzers;

/// <summary>
/// Runs one analyzer on a piece of code.
/// </summary>
internal static class AnalyzerCheck<TAnalyzer>
    where TAnalyzer : DiagnosticAnalyzer, new()
{
    /// <summary>
    /// Fails unless the analyzer reports exactly the parts of <paramref name="code"/> between <c>[|</c> and <c>|]</c>.
    /// </summary>
    public static Task RunAsync(string code)
    {
        var test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
        {
            TestCode = code,
            ReferenceAssemblies = ReferenceAssemblies.Net.Net90,
        };

        return test.RunAsync();
    }

    /// <summary>
    /// The same for statements inside a method.
    /// </summary>
    public static Task RunInMethodAsync(string statements) => RunAsync($$"""
        using System;

        public class Example
        {
            public string Method(int count)
            {
                {{statements}}
            }
        }
        """);
}
