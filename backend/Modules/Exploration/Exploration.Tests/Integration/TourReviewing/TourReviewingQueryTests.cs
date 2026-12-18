using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourReviews;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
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

    [Fact]
    public async Task Tourist_without_a_review_of_the_tour_gets_an_empty_response()
    {
        var touristId = WellKnownUsers.FourthExplorer;
        var tourId = TourSeed.PublishedMonasteries.Id;
        var client = Factory.CreateClientFor(touristId, "explorer");

        var response = await client.GetAsync($"/api/exploration/tours/{tourId}/reviews/mine");

        TourReviewSeed.All.Should().NotContain(review => review.TouristId == touristId && review.TourId == tourId);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
    }
}
