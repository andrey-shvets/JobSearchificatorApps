namespace JobReviewer.Api.Data;

internal static class DataServiceCollectionExtensions
{
    public static IServiceCollection AddData(this IServiceCollection services)
    {
        services.AddSingleton<SqliteConnectionFactory>();
        services.AddScoped<IJobsRepository, JobsRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddProblemDetails();
        services.AddExceptionHandler<DatabaseUnavailableExceptionHandler>();

        return services;
    }
}
