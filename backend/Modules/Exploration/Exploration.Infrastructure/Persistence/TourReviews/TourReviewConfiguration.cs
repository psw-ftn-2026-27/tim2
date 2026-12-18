using Exploration.Domain.TourReviews;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exploration.Infrastructure.Persistence.TourReviews;

internal static class TourReviewConfiguration
{
    public static void ConfigureTourReviews(this ModelBuilder modelBuilder)
    {
        ConfigureTourReview(modelBuilder.Entity<TourReview>());
    }

    private static void ConfigureTourReview(EntityTypeBuilder<TourReview> builder)
    {
        builder.OwnsMany(review => review.Images, images => images.ToJson());

        // A tourist has at most one review per tour (P5). Two writes at the same moment both find no review;
        // the database then refuses the second one.
        builder.HasIndex(review => new { review.TourId, review.TouristId }).IsUnique();
    }
}
