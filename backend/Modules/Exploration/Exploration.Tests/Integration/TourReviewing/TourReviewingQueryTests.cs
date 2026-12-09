using System.Net.Http.Json;
using Exploration.Application.TourReviewing;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Xunit;

namespace Exploration.Tests.Integration.TourReviewing;

public class TourReviewingQueryTests : BaseIntegrationTest
{
    public TourReviewingQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_gets_their_own_review_of_the_tour_and_not_someone_elses()
    {
        var seeded = TourReviewSeed.FifthExplorersLakesideWithOneImage;
        var client = Factory.CreateClientFor(seeded.TouristId, "explorer");

        var review = await client.GetFromJsonAsync<TourReviewDto>($"/api/exploration/tours/{seeded.TourId}/reviews/mine", JsonOptions);

        review!.Id.Should().Be(seeded.Id);
        review.Rating.Should().Be(seeded.Rating);
        review.Comment.Should().Be(seeded.Comment);
        review.ImageUrls.Should().Equal(seeded.Images.Select(image => image.Url));
        review.CompletionPercentage.Should().Be(seeded.CompletionPercentage);
        review.LastModifiedAt.Should().BeNull();
    }
}
