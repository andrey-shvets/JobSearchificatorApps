namespace JobReviewer.Api.Features.TitleType;

/// <summary>
/// New title classification of a job.
/// </summary>
/// <param name="TitleType">Title type; must not be blank. Stored trimmed.</param>
public sealed record UpdateTitleTypeRequest(string? TitleType);
