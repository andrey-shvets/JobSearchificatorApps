namespace JobReviewer.Api.Features.TitleType;

/// <summary>
/// The fixed list of title types, configuration key <c>TitleTypes</c>.
/// </summary>
public sealed class TitleTypeOptions
{
    public const string SectionKey = "TitleTypes";

    /// <summary>
    /// Title types a job can be set to, in display order, cleaned like other configured choices.
    /// </summary>
    public IReadOnlyList<string> Choices { get; set; } = [];
}
