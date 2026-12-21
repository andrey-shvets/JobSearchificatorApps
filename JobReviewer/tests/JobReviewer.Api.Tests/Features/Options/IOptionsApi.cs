using JobReviewer.Api.Features.Options;
using RestEase;

namespace JobReviewer.Api.Tests.Features.Options;

public interface IOptionsApi
{
    [Get("api/options")]
    Task<OptionsResponse> GetOptions();
}
