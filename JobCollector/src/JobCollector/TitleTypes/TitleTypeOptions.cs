namespace JobCollector.TitleTypes;

/// <summary>
/// The title type rules, configuration key <c>TitleTypeRules</c>.
/// </summary>
public sealed class TitleTypeOptions
{
    public const string SectionKey = "TitleTypeRules";

    /// <summary>
    /// The rules in the order they are tried.
    /// </summary>
    public IList<TitleTypeRule> Rules { get; } = [];
}
