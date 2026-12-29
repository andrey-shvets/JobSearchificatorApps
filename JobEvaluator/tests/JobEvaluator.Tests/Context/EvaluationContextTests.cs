using JobEvaluator.Context;

namespace JobEvaluator.Tests.Context;

public class EvaluationContextTests
{
    [Test]
    public async Task InputHash_SameFiles_IsSame()
    {
        var firstContext = new EvaluationContext([new ContextFile("cv.md", "Ten years of .NET."), new ContextFile("wishes.txt", "Remote")]);
        var secondContext = new EvaluationContext([new ContextFile("cv.md", "Ten years of .NET."), new ContextFile("wishes.txt", "Remote")]);

        await Assert.That(firstContext.InputHash).IsNotEmpty();
        await Assert.That(secondContext.InputHash).IsEqualTo(firstContext.InputHash);
    }

    [Test]
    [Arguments("resume.md", "Remote")]
    [Arguments("cv.md", "Hybrid")]
    [Arguments("cv.mdRe", "mote")]
    public async Task InputHash_NameOrContentDiffers_IsDifferent(string otherName, string otherContent)
    {
        var context = new EvaluationContext([new ContextFile("cv.md", "Remote")]);
        var otherContext = new EvaluationContext([new ContextFile(otherName, otherContent)]);

        await Assert.That(otherContext.InputHash).IsNotEqualTo(context.InputHash);
    }

    [Test]
    public async Task InputHash_OneMoreFile_IsDifferent()
    {
        var cv = new ContextFile("cv.md", "Remote");
        var context = new EvaluationContext([cv]);
        var largerContext = new EvaluationContext([cv, new ContextFile("wishes.txt", "Remote")]);

        await Assert.That(largerContext.InputHash).IsNotEqualTo(context.InputHash);
    }
}
