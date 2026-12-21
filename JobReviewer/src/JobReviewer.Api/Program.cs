using JobReviewer.Api.Features.Health;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthFeature();

var app = builder.Build();

app.MapHealthEndpoints();

var api = app.MapGroup("/api");
api.MapGet("/jobs", NotImplemented);
api.MapGet("/jobs/{id:long}", NotImplemented);
api.MapPut("/jobs/{id:long}/review", NotImplemented);
api.MapPut("/jobs/{id:long}/title-type", NotImplemented);
api.MapGet("/options", NotImplemented);

await app.RunAsync();

static IResult NotImplemented() => Results.StatusCode(StatusCodes.Status501NotImplemented);

/// <summary>
/// Entry point, public so tests can use it as <c>WebApplicationFactory&lt;Program&gt;</c>.
/// </summary>
public partial class Program;
