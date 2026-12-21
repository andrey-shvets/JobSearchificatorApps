namespace JobReviewer.Api.Features.Review;

internal static class ReviewFeature
{
    public static IServiceCollection AddReviewFeature(this IServiceCollection services)
    {
        services.AddOptions<ReviewOptions>()
            .BindConfiguration(ReviewOptions.SectionKey)
            .PostConfigure(options => options.SkipReasons = CleanSkipReasons(options.SkipReasons));

        return services;
    }

    private static string[] CleanSkipReasons(IEnumerable<string> skipReasons)
    {
        var cleanedSkipReasons = skipReasons
            .Where(reason => !string.IsNullOrWhiteSpace(reason))
            .Select(reason => reason.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase);

        return [.. cleanedSkipReasons];
    }
}
