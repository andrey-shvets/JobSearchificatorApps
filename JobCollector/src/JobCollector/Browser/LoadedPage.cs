namespace JobCollector.Browser;

/// <summary>
/// A page as the browser holds it after loading.
/// </summary>
/// <param name="Address">Final address, after all redirects.</param>
/// <param name="Html">HTML of the page.</param>
public sealed record LoadedPage(Uri Address, string Html);
