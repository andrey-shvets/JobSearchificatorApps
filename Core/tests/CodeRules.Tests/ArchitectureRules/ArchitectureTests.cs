using ArchUnitNET.Domain;
using ArchUnitNET.TUnit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace CodeRules.Tests.ArchitectureRules;

public class ArchitectureTests
{
    [Test]
    public void ApiTestFolders_MatchApiFeatureFolders()
    {
        var apiFeatures = FeaturesIn("JobReviewer.Api.Features.");
        var testedFeatures = FeaturesIn("JobReviewer.Api.Tests.Features.");

        testedFeatures.Should().NotBeEmpty().And.BeEquivalentTo(apiFeatures);
    }

    [Test]
    public void ExampleApi_IsUsedOnlyByCoreTests()
    {
        var exampleApi = Types().That().ResideInAssemblyMatching(@"^ServicesTestFramework\.ExampleApi,");

        Types().That().DoNotResideInAssemblyMatching(@"^ServicesTestFramework\.(ExampleApi|WebAppTools\.Tests),")
            .Should().NotDependOnAny(exampleApi)
            .Because("it exists only as the system under test for the Core tests")
            .Check(SolutionArchitecture.Instance);
    }

    [Test]
    public void ApiTests_DoNotUseHttpClient()
    {
        Types().That().ResideInAssemblyMatching(@"^JobReviewer\.Api\.Tests,")
            .And().DoNotResideInNamespace("JobReviewer.Api.Tests.Infrastructure")
            .Should().NotDependOnAnyTypesThat().HaveFullName(typeof(HttpClient).FullName!)
            .Because("tests call the API through RestEase interfaces")
            .Check(SolutionArchitecture.Instance);
    }

    [Test]
    public void FluentClasses_HavePrivateConstructorsAndStaticCreator()
    {
        var fluentClasses = SolutionArchitecture.Classes.Where(IsFluent).ToArray();
        var createdWithNew = fluentClasses.Where(type => HasAccessibleConstructor(type) || !HasStaticCreator(type));

        fluentClasses.Should().NotBeEmpty();
        createdWithNew.Select(type => type.FullName).Should().BeEmpty();
    }

    [Test]
    public void TestNames_ContainNoDigits()
    {
        var testNames = SolutionArchitecture.Classes
            .SelectMany(type => type.Members.OfType<MethodMember>())
            .Where(method => method.Attributes.Any(attribute => attribute.FullName == typeof(TestAttribute).FullName))
            .Select(method => $"{method.DeclaringType.Name}.{NameOf(method)}")
            .ToArray();

        testNames.Should().NotBeEmpty();
        testNames.Where(name => name.Any(char.IsAsciiDigit)).Should().BeEmpty();
    }

    private static IEnumerable<string> FeaturesIn(string namespacePrefix) =>
        SolutionArchitecture.Classes
            .Select(type => type.Namespace.FullName)
            .Where(name => name.StartsWith(namespacePrefix, StringComparison.Ordinal))
            .Select(name => name[namespacePrefix.Length..].Split('.')[0])
            .Distinct();

    /// <summary>A class is fluent when one of its public methods returns the class itself.</summary>
    private static bool IsFluent(Class type) => PublicMethodsReturning(type).Any(method => method.IsStatic == false);

    private static bool HasStaticCreator(Class type) =>
        PublicMethodsReturning(type).Any(method => method.IsStatic == true && method.MethodForm == MethodForm.Normal);

    private static bool HasAccessibleConstructor(Class type) =>
        type.Constructors.Any(constructor => constructor.IsStatic == false && constructor.Visibility != Visibility.Private);

    // The compiler names the copy method of a record "<Clone>$".
    private static IEnumerable<MethodMember> PublicMethodsReturning(Class type) =>
        type.Members.OfType<MethodMember>().Where(method =>
            method.Visibility == Visibility.Public && method.ReturnType.FullName == type.FullName && !method.Name.StartsWith('<'));

    // ArchUnitNET adds the parameter types to the name of a method.
    private static string NameOf(MethodMember method) => method.Name.Split('(')[0];
}
