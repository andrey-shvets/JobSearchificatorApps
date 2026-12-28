using System.Globalization;
using System.Reflection;

namespace JobSearch.Data;

/// <summary>
/// SQL script that brings the database from the previous version to <paramref name="Version"/>.
/// </summary>
/// <param name="Version">Database version after the script, from 1.</param>
/// <param name="Sql">Statements of the script.</param>
public sealed record MigrationScript(int Version, string Sql)
{
    /// <summary>
    /// The scripts in the <c>Schema</c> folder, in the order they run. Their file names start with the version, for example <c>0001_</c>.
    /// </summary>
    public static IReadOnlyList<MigrationScript> All => ReadAll();

    private static MigrationScript[] ReadAll()
    {
        var assembly = typeof(MigrationScript).Assembly;
        var scriptNames = assembly.GetManifestResourceNames().Where(name => name.EndsWith(".sql", StringComparison.Ordinal));

        return [.. scriptNames.Select(name => Read(assembly, name)).OrderBy(script => script.Version)];
    }

    private static MigrationScript Read(Assembly assembly, string name)
    {
        using var script = assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(script);
        var version = int.Parse(name.Split('_')[0], CultureInfo.InvariantCulture);

        return new MigrationScript(version, reader.ReadToEnd());
    }
}
