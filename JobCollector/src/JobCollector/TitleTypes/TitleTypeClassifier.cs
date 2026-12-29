using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace JobCollector.TitleTypes;

/// <summary>
/// Sets the title type of a job from its title.
/// </summary>
public sealed class TitleTypeClassifier(IOptions<TitleTypeOptions> options)
{
    /// <summary>
    /// Title type of the jobs that match no rule.
    /// </summary>
    public const string Other = "Other";

    /// <summary>
    /// Returns the title type of the first matching rule, or <see cref="Other"/>.
    /// </summary>
    public string Classify(string title)
    {
        var matchingRule = options.Value.Rules.FirstOrDefault(rule => Regex.IsMatch(title, rule.Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));

        return matchingRule?.TitleType ?? Other;
    }
}
