namespace JobReviewer.Api.Tests.Infrastructure;

/// <summary>
/// One <see cref="ApiFactory"/> with a new database and one <typeparamref name="TClient"/>, shared by all tests of a class:
/// <c>[ClassDataSource&lt;ApiFixture&lt;TClient&gt;&gt;(Shared = SharedType.PerClass)]</c>.
/// </summary>
public sealed class ApiFixture<TClient> : IAsyncDisposable
    where TClient : class
{
    public ApiFixture() => Client = ApiFactory.ClientFor<TClient>();

    public ApiFactory ApiFactory { get; } = ApiFactory.Create();

    public TClient Client { get; }

    public ValueTask DisposeAsync() => ApiFactory.DisposeAsync();
}
