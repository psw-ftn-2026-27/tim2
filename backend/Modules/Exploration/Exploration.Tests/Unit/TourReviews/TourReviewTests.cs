using Exploration.Domain.TourReviews;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourReviews;

public class TourReviewTests
{
    private static readonly Guid Tour = Guid.NewGuid();
    private static readonly Guid Tourist = WellKnownUsers.Explorer;

    [Fact]
    public void Editing_a_review_changes_its_rating_comment_and_images_and_stores_the_given_time_but_not_its_creation_time_or_completion_percentage()
    {
        var createdAt = new DateTime(2026, 5, 1, 10, 0, 0, DateTimeKind.Utc);
        var editedAt = new DateTime(2026, 5, 3, 18, 30, 0, DateTimeKind.Utc);
        var review = new TourReview(Tour, Tourist, new ReviewContent(2, "Previše gužve.", [new ReviewImage("/images/staro.jpg")]), 50, createdAt);

        review.Edit(new ReviewContent(5, "Drugi put je bilo odlično.", [new ReviewImage("/images/novo.jpg")]), editedAt);

        review.Rating.Should().Be(5);
        review.Comment.Should().Be("Drugi put je bilo odlično.");
        review.Images.Should().Equal(new ReviewImage("/images/novo.jpg"));
        review.LastModifiedAt.Should().Be(editedAt);
        review.CreatedAt.Should().Be(createdAt);
        review.CompletionPercentage.Should().Be(50);
    }
}
