using ArchUnitNET.Domain;
using ArchUnitNET.Loader;

namespace CodeRules.Tests.ArchitectureRules;

/// <summary>
/// The compiled code of the solution. A new project is added in <c>CodeRules.Tests.csproj</c>.
/// </summary>
internal static class SolutionArchitecture
{
    public static Architecture Instance { get; } = Load();

    /// <summary>
    /// The classes written by hand, without those created by the compiler and by code generators.
    /// </summary>
    public static IEnumerable<Class> Classes =>
        Instance.Classes.Where(type => !type.IsCompilerGenerated && !type.FullName.StartsWith("TUnit.Generated.", StringComparison.Ordinal));

    private static Architecture Load()
    {
        var checkedAssemblies = Path.Combine(AppContext.BaseDirectory, "CheckedAssemblies");

        return new ArchLoader()
            .LoadFilteredDirectory(checkedAssemblies, "*.dll")
            .LoadFilteredDirectory(AppContext.BaseDirectory, "CodeRules.*.dll")
            .Build();
    }
}
