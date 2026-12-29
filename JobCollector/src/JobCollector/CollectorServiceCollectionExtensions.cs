using JobCollector.Browser;
using JobCollector.Collecting;
using JobCollector.Extraction;
using JobCollector.TitleTypes;
using JobSearch.Data;
using JobSearch.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace JobCollector;

public static class CollectorServiceCollectionExtensions
{
    /// <summary>
    /// Adds everything a run needs, with the settings from <paramref name="configuration"/>.
    /// </summary>
    public static IServiceCollection AddCollector(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SearchOptions>(configuration.GetSection(SearchOptions.SectionKey));
        services.Configure<CollectingOptions>(configuration.GetSection(CollectingOptions.SectionKey));
        services.Configure<BrowserOptions>(configuration.GetSection(BrowserOptions.SectionKey));
        services.Configure<LinkedInPublicSelectorOptions>(configuration.GetSection(LinkedInPublicSelectorOptions.SectionKey));
        services.Configure<TitleTypeOptions>(options => configuration.GetSection(TitleTypeOptions.SectionKey).Bind(options.Rules));

        services.AddJobSearchLogging(nameof(JobCollector));
        services.TryAddSingleton(TimeProvider.System);
        services.AddJobSearchData();
        services.AddScoped<IPageLoader, PlaywrightPageLoader>();
        services.AddSingleton<ISearchPageExtractor, LinkedInPublicSearchPageExtractor>();
        services.AddSingleton<IJobPageExtractor, LinkedInPublicJobPageExtractor>();
        services.AddSingleton<TitleTypeClassifier>();
        services.AddSingleton<SettingsCheck>();
        services.AddScoped<CollectRun>();

        return services;
    }
}
