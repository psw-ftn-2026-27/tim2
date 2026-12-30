using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourReviewing;
using Exploration.Domain.TourReviews;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourReviewing;

public class TourReviewingCommandTests : BaseIntegrationTest
{
    private static readonly TourReviewDataDto Review = new(4, "Manastiri su vredni svakog kilometra.", ["/images/krusedol-recenzija.jpg", "/images/grgeteg-recenzija.jpg"]);

    public TourReviewingCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_writes_a_review_and_it_is_stored_with_rating_comment_images_and_completion_percentage()
    {
        var touristId = WellKnownUsers.FourthExplorer;
        var tourId = TourSeed.PublishedMonasteries.Id;
        var client = Factory.CreateClientFor(touristId, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var countBefore = arrangeContext.TourReviews.Count();

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tourId}/reviews", Review);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourReviews.Count().Should().Be(countBefore + 1);
        var stored = assertContext.TourReviews.Single(review => review.TouristId == touristId && review.TourId == tourId);
        stored.Rating.Should().Be(Review.Rating);
        stored.Comment.Should().Be(Review.Comment);
        stored.Images.Select(image => image.Url).Should().Equal(Review.ImageUrls);
        stored.CompletionPercentage.Should().BeApproximately(200.0 / 3, 0.001);
        stored.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task New_review_leaves_the_author_one_notification_with_the_tour_the_rating_and_a_link_to_the_tour()
    {
        var tour = TourSeed.PublishedMonasteries;
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var before = await NotificationsOfAsync(tour.AuthorId);

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tour.Id}/reviews", Review);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var received = (await NotificationsOfAsync(tour.AuthorId))
            .Where(notification => before.All(old => old.Id != notification.Id));
        received.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Type = "TourReview",
            Title = "New tour review",
            Text = $"Your tour {tour.Name} was rated {Review.Rating} out of 5.",
            Link = $"/exploration/tours/{tour.Id}"
        });
    }

    [Fact]
    public async Task Review_rejected_by_the_domain_is_not_stored()
    {
        var touristId = WellKnownUsers.FourthExplorer;
        var client = Factory.CreateClientFor(touristId, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var countBefore = arrangeContext.TourReviews.Count();

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{TourSeed.PublishedBridgesWithTwoKeyPoints.Id}/reviews", Review);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourReviews.Count().Should().Be(countBefore);
    }

    [Fact]
    public async Task Conditions_are_checked_on_the_latest_run_and_not_on_an_older_one_with_a_better_percentage()
    {
        var touristId = WellKnownUsers.SixthExplorer;
        var tourId = TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Id;
        var client = Factory.CreateClientFor(touristId, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var countBefore = arrangeContext.TourReviews.Count();

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{tourId}/reviews", Review);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourReviews.Count().Should().Be(countBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_write_a_review()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{TourSeed.PublishedMonasteries.Id}/reviews", Review);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_write_a_review()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync($"/api/exploration/tours/{TourSeed.PublishedMonasteries.Id}/reviews", Review);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tourist_edits_their_review_and_the_new_rating_comment_and_images_are_stored()
    {
        var seeded = TourReviewSeed.FifthExplorersLakesideWithOneImage;
        var client = Factory.CreateClientFor(seeded.TouristId, "explorer");
        var edited = new TourReviewDataDto(5, "Drugi put je cela obala bila otvorena.", ["/images/palic-novo.jpg"]);

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{seeded.TourId}/reviews/mine", edited);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.TourReviews.Single(review => review.Id == seeded.Id);
        stored.Rating.Should().Be(edited.Rating);
        stored.Comment.Should().Be(edited.Comment);
        stored.Images.Should().Equal(new ReviewImage("/images/palic-novo.jpg"));
        stored.LastModifiedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Changed_review_of_an_archived_tour_leaves_the_author_one_notification_with_a_link_to_their_tours()
    {
        var tour = TourSeed.ArchivedCastle;
        var seeded = TourReviewSeed.EighthExplorersArchivedCastle;
        var client = Factory.CreateClientFor(seeded.TouristId, "explorer");
        var edited = new TourReviewDataDto(2, "Konjušnica je bila zatvorena.", []);
        var before = await NotificationsOfAsync(tour.AuthorId);

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tour.Id}/reviews/mine", edited);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var received = (await NotificationsOfAsync(tour.AuthorId))
            .Where(notification => before.All(old => old.Id != notification.Id));
        received.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Type = "TourReview",
            Title = "Tour review changed",
            Text = $"A review of your tour {tour.Name} was changed. The rating is now {edited.Rating} out of 5.",
            Link = "/exploration/mine"
        });
    }

    [Fact]
    public async Task Editing_a_review_the_tourist_does_not_have_is_rejected_and_nothing_is_stored()
    {
        var touristId = WellKnownUsers.FourthExplorer;
        var tourId = TourSeed.PublishedMonasteries.Id;
        var client = Factory.CreateClientFor(touristId, "explorer");

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{tourId}/reviews/mine", Review);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.TourReviews.Should().NotContain(review => review.TouristId == touristId && review.TourId == tourId);
    }

    [Fact]
    public async Task Anonymous_user_cannot_edit_a_review()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{TourSeed.PublishedLakeside.Id}/reviews/mine", Review);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_edit_a_review()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync($"/api/exploration/tours/{TourSeed.PublishedLakeside.Id}/reviews/mine", Review);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
