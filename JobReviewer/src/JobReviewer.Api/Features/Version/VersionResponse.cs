namespace JobReviewer.Api.Features.Version;

/// <summary>
/// Version of the app.
/// </summary>
/// <param name="Version">Major, minor and patch, for example <c>0.1.15</c>. The patch number grows with each commit.</param>
public sealed record VersionResponse(string Version);
