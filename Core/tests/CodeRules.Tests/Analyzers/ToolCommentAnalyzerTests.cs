using CodeRules.Analyzers;

namespace CodeRules.Tests.Analyzers;

public class ToolCommentAnalyzerTests
{
    [Test]
    [Arguments("[|// Stryker disable once all|]")]
    [Arguments("[|// Stryker restore all|]")]
    [Arguments("[|//stryker disable all : not needed|]")]
    [Arguments("[|// ReSharper disable once UnusedMember.Global|]")]
    [Arguments("[|/* ReSharper restore All */|]")]
    public async Task CommentThatControlsTool_IsReported(string comment) =>
        await AnalyzerCheck<ToolCommentAnalyzer>.RunAsync(comment);

    [Test]
    [Arguments("// Stryker.NET sets this variable in every test process it starts.")]
    [Arguments("// The mutation run uses Stryker, which cannot disable this check.")]
    [Arguments("/// <summary>ReSharper disable</summary>")]
    public async Task CommentAboutTool_IsNotReported(string comment) =>
        await AnalyzerCheck<ToolCommentAnalyzer>.RunAsync($"{comment}\npublic class Example;");
}
