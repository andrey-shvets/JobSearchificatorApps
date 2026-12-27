using System.Text.Json;
using JobReviewer.Api.Features.Jobs;
using JobReviewer.Api.Features.Review;

namespace JobReviewer.Api.Features.Options;

/// <summary>
/// Fixed value lists of the job list filters, spelled as in the database.
/// </summary>
internal static class FilterChoices
{
    /// <summary>
    /// Verdict filter value for jobs without a verdict; never stored.
    /// </summary>
    public const string NoVerdict = "none";

    public static IReadOnlyList<string> ReviewStatuses { get; } = NamesOf<ReviewStatus>();

    public static IReadOnlyList<string> Verdicts { get; } = [.. NamesOf<Verdict>(), NoVerdict];

    /// <summary>
    /// The names of an enum as requests and the database spell them, in declared order.
    /// </summary>
    // Enum.GetNames returns names ordered by value, which is the declared order for these enums.
    public static string[] NamesOf<TEnum>()
        where TEnum : struct, Enum => [.. Enum.GetNames<TEnum>().Select(JsonNamingPolicy.CamelCase.ConvertName)];
}
