using JobReviewer.Api.Features.Health;
using JobReviewer.Api.Features.Options;
using JobReviewer.Api.Features.Review;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthFeature();
builder.Services.AddReviewFeature();

var app = builder.Build();

app.MapHealthEndpoints();
app.MapOptionsEndpoints();

var api = app.MapGroup("/api");
api.MapGet("/jobs", NotImplemented);
api.MapGet("/jobs/{id:long}", NotImplemented);
api.MapPut("/jobs/{id:long}/review", NotImplemented);
api.MapPut("/jobs/{id:long}/title-type", NotImplemented);

await app.RunAsync();

static IResult NotImplemented() => Results.StatusCode(StatusCodes.Status501NotImplemented);

/// <summary>
/// Entry point, public so tests can use it as <c>WebApplicationFactory&lt;Program&gt;</c>.
/// </summary>
public partial class Program;
