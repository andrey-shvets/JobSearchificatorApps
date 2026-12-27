using Microsoft.Playwright;

namespace JobReviewer.UI.Tests.Features.Jobs;

/// <summary>
/// The review of the selected job in the job details.
/// </summary>
public sealed class ReviewSection(IPage page)
{
    public ILocator Applied => Button("Applied");

    public ILocator Shortlisted => Button("Shortlisted");

    public ILocator ResetToNew => Button("Reset to new");

    public ILocator Note => Section.GetByRole(AriaRole.Textbox, new LocatorGetByRoleOptions { Name = "Note" });

    public ILocator Save => Button("Save");

    public ILocator SkipReasons => Section.GetByRole(AriaRole.Group, new LocatorGetByRoleOptions { Name = "Skip" }).GetByRole(AriaRole.Button);

    /// <summary>
    /// The window shown when another job is selected before the review is saved.
    /// </summary>
    public ILocator UnsavedReviewWindow => page.GetByRole(AriaRole.Dialog, new PageGetByRoleOptions { Name = "The review is not saved." });

    private ILocator Section => page.GetByRole(AriaRole.Region, new PageGetByRoleOptions { Name = "Review", Exact = true });

    public ILocator UnsavedReviewButton(string name) =>
        UnsavedReviewWindow.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = name, Exact = true });

    public ILocator SkipReason(string reason) => Button(reason);

    /// <summary>
    /// How many lines of text the note field shows without scrolling.
    /// </summary>
    public Task<double> GetVisibleNoteLines() => Note.EvaluateAsync<double>("note => note.clientHeight / parseFloat(getComputedStyle(note).lineHeight)");

    private ILocator Button(string name) => Section.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = name, Exact = true });
}
