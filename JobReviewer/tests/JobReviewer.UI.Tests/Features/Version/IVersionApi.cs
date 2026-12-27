using JobReviewer.Api.Features.Version;
using RestEase;

namespace JobReviewer.UI.Tests.Features.Version;

public interface IVersionApi
{
    [Get("api/version")]
    Task<VersionResponse> GetVersion();
}
