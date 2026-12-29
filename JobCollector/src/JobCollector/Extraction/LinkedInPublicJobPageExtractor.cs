using AngleSharp.Dom;
using JobCollector.Browser;
using Microsoft.Extensions.Options;

namespace JobCollector.Extraction;

/// <summary>
/// Reads LinkedIn's job page as it is shown without login. This page has no workplace type and no salary of its own.
/// </summary>
public sealed class LinkedInPublicJobPageExtractor(IOptions<LinkedInPublicSelectorOptions> selectors) : IJobPageExtractor
{
    public ExtractedJob Extract(LoadedPage page)
    {
        var reader = new PageReader(page);
        var options = selectors.Value;

        return new ExtractedJob
        {
            ExternalId = reader.ReadRequired(options.ExternalId, nameof(options.ExternalId), PageReader.FindExternalId),
            Title = reader.ReadRequired(options.Title, nameof(options.Title), PlainText.InOneLine),
            Company = reader.ReadRequired(options.Company, nameof(options.Company), PlainText.InOneLine),
            Location = reader.ReadRequired(options.Location, nameof(options.Location), PlainText.InOneLine),
            Description = reader.ReadRequired(options.Description, nameof(options.Description), PlainText.WithLines),
            EmploymentType = ReadOptional(reader.Find(options.EmploymentType)),
            WorkplaceType = null,
            Salary = null,
        };
    }

    private static string? ReadOptional(IElement? element)
    {
        if (element is null)
            return null;

        return PlainText.InOneLine(element);
    }
}
