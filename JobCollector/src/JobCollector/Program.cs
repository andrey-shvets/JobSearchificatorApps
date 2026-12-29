using JobCollector;
using JobCollector.Collecting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });
builder.Configuration.AddJsonFile("selectors.json", optional: false);
builder.Services.AddCollector(builder.Configuration);

using var host = builder.Build();
await using var scope = host.Services.CreateAsyncScope();

try
{
    await scope.ServiceProvider.GetRequiredService<CollectRun>().RunAsync(CancellationToken.None);
    return 0;
}
catch (RunStoppedException)
{
    // The run has logged the reason.
    return 1;
}
