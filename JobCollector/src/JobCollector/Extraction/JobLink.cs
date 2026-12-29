namespace JobCollector.Extraction;

/// <summary>
/// A job found on a search page.
/// </summary>
/// <param name="ExternalId">ID LinkedIn gives the job.</param>
/// <param name="Url">Address of the job page, without tracking parameters.</param>
public sealed record JobLink(string ExternalId, string Url);
