using CodeRules.Analyzers;

namespace CodeRules.Tests.Analyzers;

public class MultiLineTernaryAnalyzerTests
{
    [Test]
    [Arguments("""
        return [|count == 0
            ? "none"
            : "some"|];
        """)]
    [Arguments("""
        var text = [|count == 0 ? "none"
            : "some"|];

        return text;
        """)]
    public async Task TernaryOnSeveralLines_IsReported(string statements) =>
        await AnalyzerCheck<MultiLineTernaryAnalyzer>.RunInMethodAsync(statements);

    [Test]
    [Arguments("""
        return count == 0 ? "none" : "some";
        """)]
    [Arguments("""
        return string.Concat(
            "count: ",
            count == 0 ? "none" : "some");
        """)]
    [Arguments("""
        if (count == 0)
            return "none";

        return "some";
        """)]
    public async Task TernaryOnOneLineOrIf_IsNotReported(string statements) =>
        await AnalyzerCheck<MultiLineTernaryAnalyzer>.RunInMethodAsync(statements);
}
