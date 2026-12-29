using JobCollector.Tests.Infrastructure;
using JobCollector.TitleTypes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace JobCollector.Tests.TitleTypes;

/// <summary>
/// Uses the rules from the settings file of the Collector.
/// </summary>
public class TitleTypeClassifierTests
{
    [Test]
    [Arguments("Senior SDET", "SDET")]
    [Arguments("Software Development Engineer in Test", "SDET")]
    [Arguments("Software Engineer in Test (.NET)", "SDET")]
    [Arguments("Manual Tester", "Manual QA")]
    [Arguments("QA Engineer (Manual)", "Manual QA")]
    [Arguments("Manual and Automation Tester", "QA")]
    [Arguments("Manual/Automated Testing Engineer", "QA")]
    [Arguments("QA Automation Engineer", "QA")]
    [Arguments("Quality Assurance Lead", "QA")]
    [Arguments("Software Quality Engineer", "QA")]
    [Arguments("Test Automation Developer", "QA")]
    [Arguments("Automation (.NET)", "QA")]
    [Arguments("Automation Developer", "Software Developer")]
    [Arguments("Senior .NET Engineer", "Software Developer")]
    [Arguments("Software Engineer", "Software Developer")]
    [Arguments("C# Programmer", "Software Developer")]
    [Arguments("Backend Engineer", "Software Developer")]
    [Arguments("Frontend Engineer", "Software Developer")]
    [Arguments("Full Stack Engineer", "Software Developer")]
    public void Classify_Title_ReturnsTitleType(string title, string expectedTitleType) => ShouldBeClassifiedAs(title, expectedTitleType);

    [Test]
    [Arguments("senior sdet", "SDET")]
    [Arguments("MANUAL TESTER", "Manual QA")]
    [Arguments("qa engineer", "QA")]
    [Arguments("SOFTWARE ENGINEER", "Software Developer")]
    public void Classify_DifferentLetterCase_ReturnsSameTitleType(string title, string expectedTitleType) => ShouldBeClassifiedAs(title, expectedTitleType);

    [Test]
    [Arguments("Data Engineer")]
    [Arguments("Contest Manager")]
    public void Classify_NoMatchingRule_ReturnsOther(string title) => ShouldBeClassifiedAs(title, "Other");

    [Test]
    public void Rules_UseOnlyTitleTypesOfReviewer()
    {
        var rules = CollectorSettings.Get<IOptions<TitleTypeOptions>>().Value.Rules;
        var reviewerTitleTypes = CollectorSettings.Reviewer.GetSection("TitleTypes").Get<string[]>();

        rules.Should().NotBeEmpty();
        var usedTitleTypes = rules.Select(rule => rule.TitleType).Append(TitleTypeClassifier.Other).Distinct();
        usedTitleTypes.Should().BeSubsetOf(reviewerTitleTypes);
    }

    private static void ShouldBeClassifiedAs(string title, string expectedTitleType)
    {
        var classifier = CollectorSettings.Get<TitleTypeClassifier>();

        var titleType = classifier.Classify(title);

        titleType.Should().Be(expectedTitleType);
    }
}
