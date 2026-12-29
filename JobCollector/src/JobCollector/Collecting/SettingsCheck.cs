using System.Text.RegularExpressions;
using JobCollector.Browser;
using JobCollector.TitleTypes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace JobCollector.Collecting;

/// <summary>
/// Finds wrong settings before a run changes or opens anything.
/// </summary>
public sealed class SettingsCheck(
    IConfiguration configuration,
    IOptions<SearchOptions> searchOptions,
    IOptions<CollectingOptions> collectingOptions,
    IOptions<BrowserOptions> browserOptions,
    IOptions<TitleTypeOptions> titleTypeOptions)
{
    /// <summary>
    /// Checks all settings.
    /// </summary>
    /// <exception cref="RunStoppedException">A setting is wrong. The message names it.</exception>
    public void Run()
    {
        try
        {
            RequireText(configuration.GetConnectionString("Default"), "ConnectionStrings:Default");
            CheckSearch(searchOptions.Value);
            CheckLimits(collectingOptions.Value);
            CheckTitleTypeRules(titleTypeOptions.Value.Rules);

            // Reading the value converts it, which fails for a wrong type.
            _ = browserOptions.Value;
        }
        catch (InvalidOperationException exception)
        {
            // A value cannot be converted, for example a word instead of a number. The message names the setting.
            throw new RunStoppedException(exception.Message);
        }
    }

    private static void CheckSearch(SearchOptions search)
    {
        RequireText(search.Name, $"{SearchOptions.SectionKey}:{nameof(search.Name)}");
        RequireText(search.Link, $"{SearchOptions.SectionKey}:{nameof(search.Link)}");
    }

    private static void CheckLimits(CollectingOptions collecting)
    {
        const string MustBePositive = "must be 1 or more";

        Require(collecting.BatchSize > 0, $"{CollectingOptions.SectionKey}:{nameof(collecting.BatchSize)}", MustBePositive);
        Require(collecting.MaxBatches > 0, $"{CollectingOptions.SectionKey}:{nameof(collecting.MaxBatches)}", MustBePositive);
        Require(collecting.MinPause >= TimeSpan.Zero, $"{CollectingOptions.SectionKey}:{nameof(collecting.MinPause)}", "must not be negative");
        Require(collecting.MaxPause >= collecting.MinPause, $"{CollectingOptions.SectionKey}:{nameof(collecting.MaxPause)}", $"must not be shorter than '{nameof(collecting.MinPause)}'");
    }

    private static void CheckTitleTypeRules(IList<TitleTypeRule> rules)
    {
        foreach (var (index, rule) in rules.Index())
        {
            var ruleKey = $"{TitleTypeOptions.SectionKey}:{index}";
            RequireText(rule.TitleType, $"{ruleKey}:{nameof(rule.TitleType)}");

            // An empty pattern would match every title.
            RequireText(rule.Pattern, $"{ruleKey}:{nameof(rule.Pattern)}");
            Require(IsRegularExpression(rule.Pattern), $"{ruleKey}:{nameof(rule.Pattern)}", "is not a valid regular expression");
        }
    }

    private static bool IsRegularExpression(string pattern)
    {
        try
        {
            _ = new Regex(pattern);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static void RequireText(string? value, string settingKey) => Require(!string.IsNullOrWhiteSpace(value), settingKey, "must not be empty");

    private static void Require(bool isValid, string settingKey, string rule)
    {
        if (!isValid)
            throw new RunStoppedException($"The setting '{settingKey}' {rule}.");
    }
}
