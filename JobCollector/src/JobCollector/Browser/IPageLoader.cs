namespace JobCollector.Browser;

public interface IPageLoader
{
    /// <summary>
    /// Opens <paramref name="link"/> and returns the page it leads to.
    /// </summary>
    Task<LoadedPage> LoadAsync(string link, CancellationToken cancellationToken);
}
