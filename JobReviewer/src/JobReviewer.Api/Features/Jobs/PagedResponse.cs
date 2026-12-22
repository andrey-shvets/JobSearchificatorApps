namespace JobReviewer.Api.Features.Jobs;

/// <summary>
/// One page of a list.
/// </summary>
/// <param name="Items">Items of the requested page.</param>
/// <param name="TotalCount">Number of items in the whole list.</param>
public sealed record PagedResponse<TItem>(IReadOnlyList<TItem> Items, int TotalCount);
