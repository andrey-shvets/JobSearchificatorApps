using JobSearch.Data.Evaluations;
using JobSearch.Data.Jobs;
using JobSearch.Data.Review;
using Microsoft.Extensions.DependencyInjection;

namespace JobSearch.Data;

public static class DataServiceCollectionExtensions
{
    /// <summary>
    /// Adds the repositories and the migration of the database named by the <c>Default</c> connection string.
    /// </summary>
    public static IServiceCollection AddJobSearchData(this IServiceCollection services)
    {
        services.AddSingleton<SqliteConnectionFactory>();
        services.AddSingleton(provider => new DatabaseMigrator(provider.GetRequiredService<SqliteConnectionFactory>(), MigrationScript.All));
        services.AddScoped<IJobsRepository, JobsRepository>();
        services.AddScoped<IEvaluationRepository, EvaluationRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();

        return services;
    }
}
