using RestEase;

namespace JobReviewer.Api.Tests.Features.Health;

public interface IHealthApi
{
    [Get("health")]
    [AllowAnyStatusCode]
    Task<HttpResponseMessage> GetHealth();
}
