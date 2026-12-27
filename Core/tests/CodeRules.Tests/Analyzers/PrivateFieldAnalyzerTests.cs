using CodeRules.Analyzers;

namespace CodeRules.Tests.Analyzers;

public class PrivateFieldAnalyzerTests
{
    [Test]
    [Arguments("private readonly string [|name|] = string.Empty;")]
    [Arguments("private static readonly object [|Gate|] = new object();")]
    [Arguments("int [|count|];")]
    [Arguments("""
        private int [|count|];

        public int Next() => Add(count);

        private static int Add(int value) => value + 1;
        """)]
    public async Task PrivateField_IsReported(string members) => await RunAsync(members);

    [Test]
    [Arguments("private const int Maximum = 5;")]
    [Arguments("private string Name { get; } = string.Empty;")]
    [Arguments("public string Name => field ??= string.Empty;")]
    [Arguments("public event EventHandler Changed;")]
    public async Task ConstantOrPropertyOrEvent_IsNotReported(string members) => await RunAsync(members);

    [Test]
    [Arguments("""
        private int count;

        public int Next() => Interlocked.Increment(ref count);
        """)]
    [Arguments("""
        private int count;

        public bool Read(string text) => int.TryParse(text, out count);
        """)]
    [Arguments("""
        private int count;

        public ref int Count() => ref count;
        """)]
    public async Task FieldPassedByRef_IsNotReported(string members) => await RunAsync(members);

    [Test]
    public async Task ParameterOfPrimaryConstructor_IsNotReported() =>
        await AnalyzerCheck<PrivateFieldAnalyzer>.RunAsync("""
            public class Example(string name)
            {
                public int Length() => name.Length;
            }
            """);

    private static Task RunAsync(string members) => AnalyzerCheck<PrivateFieldAnalyzer>.RunAsync($$"""
        using System;
        using System.Threading;

        public class Example
        {
            {{members}}
        }
        """);
}
