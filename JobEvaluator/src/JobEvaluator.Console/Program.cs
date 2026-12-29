using JobEvaluator;
using JobEvaluator.Evaluating;
using JobSearch.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });
builder.Services.AddEvaluator(builder.Configuration);

using var host = builder.Build();
host.Services.StartTracing();
await using var scope = host.Services.CreateAsyncScope();

try
{
    await scope.ServiceProvider.GetRequiredService<EvaluationRun>().RunAsync(CancellationToken.None);
    return 0;
}
catch (RunStoppedException)
{
    // The run has logged the reason.
    return 1;
}
