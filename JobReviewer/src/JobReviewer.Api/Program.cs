using System.Text.Json;
using System.Text.Json.Serialization;
using JobReviewer.Api.Data;
using JobReviewer.Api.Features.Health;
using JobReviewer.Api.Features.Jobs;
using JobReviewer.Api.Features.Options;
using JobReviewer.Api.Features.Review;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
builder.Services.AddData();
builder.Services.AddHealthFeature();
builder.Services.AddReviewFeature();

var app = builder.Build();

app.UseExceptionHandler();

app.MapHealthEndpoints();
app.MapJobsEndpoints();
app.MapOptionsEndpoints();

var api = app.MapGroup("/api");
api.MapGet("/jobs/{id:long}", NotImplemented);
api.MapPut("/jobs/{id:long}/review", NotImplemented);
api.MapPut("/jobs/{id:long}/title-type", NotImplemented);

await app.RunAsync();

static IResult NotImplemented() => Results.StatusCode(StatusCodes.Status501NotImplemented);

/// <summary>
/// Entry point, public so tests can use it as <c>WebApplicationFactory&lt;Program&gt;</c>.
/// </summary>
public partial class Program;
