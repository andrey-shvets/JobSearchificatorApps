using JobReviewer.Api.Features.Options;

namespace JobReviewer.Api.Features.Review;

internal static class ReviewFeature
{
    public static IServiceCollection AddReviewFeature(this IServiceCollection services)
    {
        services.AddOptions<ReviewOptions>()
            .BindConfiguration(ReviewOptions.SectionKey)
            .PostConfigure(options => options.SkipReasons = ChoiceList.Clean(options.SkipReasons));

        return services;
    }
}
