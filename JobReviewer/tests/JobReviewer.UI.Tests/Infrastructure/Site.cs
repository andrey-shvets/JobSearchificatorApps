using TUnit.Core.Interfaces;

namespace JobReviewer.UI.Tests.Infrastructure;

/// <summary>
/// The running site: API and Angular dev server, started once and shared by all tests that only read data. Tests that save data use their own site.
/// </summary>
public sealed class Site : IAsyncInitializer, IAsyncDisposable
{
    public ApiServer ApiServer { get; } = ApiServer.Start();

    public string Url => UiServer?.Url ?? throw new InvalidOperationException("The site is not started.");

    private UiServer? UiServer { get; set; }

    public async Task InitializeAsync() => UiServer = await UiServer.StartAsync(ApiServer.Url);

    public async ValueTask DisposeAsync()
    {
        UiServer?.Dispose();
        await ApiServer.DisposeAsync();
    }
}
