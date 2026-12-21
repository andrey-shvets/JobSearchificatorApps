var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var api = app.MapGroup("/api");
api.MapGet("/jobs", NotImplemented);
api.MapGet("/jobs/{id:long}", NotImplemented);
api.MapPut("/jobs/{id:long}/review", NotImplemented);
api.MapPut("/jobs/{id:long}/title-type", NotImplemented);
api.MapGet("/options", NotImplemented);

app.Run();

static IResult NotImplemented() => Results.StatusCode(StatusCodes.Status501NotImplemented);
