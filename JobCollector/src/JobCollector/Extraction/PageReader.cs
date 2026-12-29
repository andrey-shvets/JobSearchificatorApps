using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using JobCollector.Browser;
using JobCollector.Collecting;

namespace JobCollector.Extraction;

/// <summary>
/// Finds the parts of a LinkedIn page. Errors name the address of the page and the setting of the selector.
/// </summary>
internal sealed partial class PageReader(LoadedPage page)
{
    private IDocument Document { get; } = new HtmlParser().ParseDocument(page.Html);

    /// <summary>
    /// Returns the external ID from the attribute of <paramref name="element"/> that names a job.
    /// </summary>
    public static string? FindExternalId(IElement element) =>
        element.Attributes
            .Select(attribute => JobUrn().Match(attribute.Value))
            .Where(match => match.Success)
            .Select(match => match.Groups["id"].Value)
            .FirstOrDefault();

    public IReadOnlyList<IElement> FindAll(string selector) => [.. Document.QuerySelectorAll(selector)];

    public IElement? Find(string selector) => Document.QuerySelector(selector);

    /// <summary>
    /// Returns the value that <paramref name="read"/> takes from the element of <paramref name="selector"/>.
    /// </summary>
    /// <exception cref="RunStoppedException">The element does not exist or the value is empty.</exception>
    public string ReadRequired(string selector, string selectorName, Func<IElement, string?> read)
    {
        var element = Find(selector);
        var value = element is null ? null : read(element);

        if (string.IsNullOrEmpty(value))
            throw Missing(selectorName);

        return value;
    }

    public RunStoppedException Missing(string selectorName) =>
        new($"Nothing found for the selector '{LinkedInPublicSelectorOptions.SectionKey}:{selectorName}' on the page {page.Address}.");

    [GeneratedRegex("^urn:li:jobPosting:(?<id>[0-9]+)$")]
    private static partial Regex JobUrn();
}
