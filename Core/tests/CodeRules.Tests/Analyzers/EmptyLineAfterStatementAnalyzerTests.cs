using CodeRules.Analyzers;

namespace CodeRules.Tests.Analyzers;

public class EmptyLineAfterStatementAnalyzerTests
{
    [Test]
    [Arguments("""
        var exception = new Exception
        {
            Source = "test",
        }[|;|]
        return exception.Source;
        """)]
    [Arguments("""
        var text = string.Concat(
            "a",
            "b")[|;|]
        // A comment is not an empty line.
        return text;
        """)]
    [Arguments("""
        if (count == 0)
            return "none"[|;|]
        return "some";
        """)]
    [Arguments("""
        switch (count)
        {
            case 0:
                var text = string.Concat(
                    "a",
                    "b")[|;|]
                return text;
            default:
                return "some";
        }
        """)]
    public async Task NextStatementOnNextLine_IsReported(string statements) =>
        await AnalyzerCheck<EmptyLineAfterStatementAnalyzer>.RunInMethodAsync(statements);

    [Test]
    [Arguments("""
        var exception = new Exception
        {
            Source = "test",
        };

        return exception.Source;
        """)]
    [Arguments("""
        var first = "a";
        var second = "b";
        return first + second;
        """)]
    [Arguments("""
        return string.Concat(
            "a",
            "b");
        """)]
    public async Task EmptyLineOrOneLineOrNoNextStatement_IsNotReported(string statements) =>
        await AnalyzerCheck<EmptyLineAfterStatementAnalyzer>.RunInMethodAsync(statements);

    [Test]
    public async Task StatementEndingInBrace_IsLeftToStyleCop() =>
        await AnalyzerCheck<EmptyLineAfterStatementAnalyzer>.RunInMethodAsync("""
            if (count == 0)
            {
                return "none";
            }
            return "some";
            """);
}
