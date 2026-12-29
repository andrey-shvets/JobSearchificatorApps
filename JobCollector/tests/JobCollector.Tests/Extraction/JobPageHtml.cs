using JobCollector.Extraction;

namespace JobCollector.Tests.Extraction;

/// <summary>
/// A short job page with the element names and classes of LinkedIn's public job pages.
/// </summary>
public static class JobPageHtml
{
    // Each field with the part of the page that shows it, named like its selector.
    private static Dictionary<string, string> Fields { get; } = new()
    {
        [nameof(LinkedInPublicSelectorOptions.ExternalId)] = """<button data-semaphore-content-type="JOB" data-semaphore-content-urn="urn:li:jobPosting:4012345678">Report</button>""",
        [nameof(LinkedInPublicSelectorOptions.Title)] = """<h1 class="top-card-layout__title topcard__title">Software Engineer</h1>""",
        [nameof(LinkedInPublicSelectorOptions.Company)] = """<span class="topcard__flavor"><a class="topcard__org-name-link">Acme</a></span>""",
        [nameof(LinkedInPublicSelectorOptions.Location)] = """<span class="topcard__flavor topcard__flavor--bullet">Warsaw, Mazowieckie, Poland</span>""",
        [nameof(LinkedInPublicSelectorOptions.Description)] = """<div class="show-more-less-html__markup">We build software.</div>""",
        [nameof(LinkedInPublicSelectorOptions.EmploymentType)] = """
            <li class="description__job-criteria-item">
              <h3 class="description__job-criteria-subheader">Employment type</h3>
              <span class="description__job-criteria-text">Full-time</span>
            </li>
            """,
    };

    /// <summary>
    /// Returns the page without <paramref name="missingField"/>.
    /// </summary>
    public static string Without(string missingField) =>
        Create(Fields.Where(field => field.Key != missingField).Select(field => field.Value));

    /// <summary>
    /// Returns the page with <paramref name="descriptionHtml"/> as the job description.
    /// </summary>
    public static string WithDescription(string descriptionHtml) =>
        Create(Fields.Values.Select(html => html.Replace("We build software.", descriptionHtml, StringComparison.Ordinal)));

    private static string Create(IEnumerable<string> shownFields)
    {
        // Always present, so that another criterion is not taken for the employment type.
        const string SeniorityLevel = """
            <li class="description__job-criteria-item">
              <h3 class="description__job-criteria-subheader">Seniority level</h3>
              <span class="description__job-criteria-text">Mid-Senior level</span>
            </li>
            """;

        return $"<html><body>{SeniorityLevel}{string.Join('\n', shownFields)}</body></html>";
    }
}
