using System.Text.Json;
using System.Text.Json.Serialization;
using JobReviewer.Api.Data;
using JobReviewer.Api.Features.Health;
using JobReviewer.Api.Features.Jobs;
using JobReviewer.Api.Features.Options;
using JobReviewer.Api.Features.Review;
using JobReviewer.Api.Features.TitleType;
using JobReviewer.Api.Features.Version;
using JobReviewer.Api.OpenApi;
using JobSearch.Logging;
using SerilogTracing;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});

// A build starts the API too, and must not write to its log and trace files.
if (!OpenApiContract.IsBeingGenerated)
{
    builder.Services.AddJobSearchLogging(builder.Environment.ApplicationName);

    builder.Services.AddJobSearchTracing(builder.Environment.ApplicationName, instrument => instrument.AspNetCoreRequests(options =>
    {
        // "l" writes the values without quotation marks.
        options.MessageTemplate = "HTTP {RequestMethod:l} {RequestPath:l}";
        options.IncomingTraceParent = IncomingTraceParent.Ignore;
    }));
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOpenApiContract();
builder.Services.AddData();
builder.Services.AddHealthFeature();
builder.Services.AddReviewFeature();
builder.Services.AddTitleTypeFeature();

var app = builder.Build();

app.UseExceptionHandler();

app.MapHealthEndpoints();
app.MapJobsEndpoints();
app.MapOptionsEndpoints();
app.MapReviewEndpoints();
app.MapTitleTypeEndpoints();
app.MapVersionEndpoints();

// A build must not touch the database.
if (!OpenApiContract.IsBeingGenerated)
{
    app.Services.StartTracing();
    app.Logger.LogAppStarted(typeof(Program).Assembly);
    await app.InitializeDatabaseAsync();
}

await app.RunAsync();

/// <summary>
/// Entry point, public so tests can use it as <c>WebApplicationFactory&lt;Program&gt;</c>.
/// </summary>
public partial class Program;
