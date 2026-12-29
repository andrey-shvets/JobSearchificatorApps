using JobEvaluator.Context;
using JobEvaluator.Evaluating;
using JobSearch.Data;
using JobSearch.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace JobEvaluator;

public static class EvaluatorServiceCollectionExtensions
{
    /// <summary>
    /// Adds everything a run needs, with the settings from <paramref name="configuration"/>.
    /// </summary>
    public static IServiceCollection AddEvaluator(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<EvaluationContextOptions>(configuration.GetSection(EvaluationContextOptions.SectionKey));

        services.AddJobSearchLogging(nameof(JobEvaluator));
        services.AddJobSearchTracing(nameof(JobEvaluator));
        services.TryAddSingleton(TimeProvider.System);
        services.AddJobSearchData();
        services.AddSingleton<EvaluationContextReader>();
        services.AddSingleton<IJobEvaluator>(new MockJobEvaluator(Random.Shared));
        services.AddScoped<EvaluationRun>();

        return services;
    }
}
