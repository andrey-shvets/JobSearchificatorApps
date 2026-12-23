namespace JobReviewer.Api.Features.Options;

/// <summary>
/// Configured lists of choices: cleaning them, and finding a user's value in them.
/// </summary>
internal static class ChoiceList
{
    /// <summary>
    /// Drops blank entries, trims the rest, and drops case-insensitive duplicates, keeping the first.
    /// </summary>
    public static string[] Clean(IEnumerable<string> choices)
    {
        var cleanedChoices = choices
            .Where(choice => !string.IsNullOrWhiteSpace(choice))
            .Select(choice => choice.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase);

        return [.. cleanedChoices];
    }

    /// <summary>
    /// Returns the choice that equals <paramref name="value"/> ignoring case, in its configured spelling; <see langword="null"/> when none does.
    /// </summary>
    public static string? Find(IReadOnlyList<string> choices, string value) =>
        choices.FirstOrDefault(choice => string.Equals(choice, value, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Error text listing the allowed choices.
    /// </summary>
    public static string MustBeOneOf(IReadOnlyList<string> choices) => $"Must be one of: {string.Join(", ", choices)}.";
}
