using Exploration.Domain.Locations;
using Exploration.Domain.TourReviews;
using Exploration.Domain.TourSessions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourReviews;

public class TourReviewWritingTests
{
    private static readonly Guid Tourist = WellKnownUsers.Explorer;
    private static readonly Location Position = new(45.2671, 19.8335);
    private static readonly ReviewContent Content = new(5, "Odlično.", []);

    private readonly TourReviewWriting _reviewWriting = new();

    private static Tour CreateTourWithKeyPoints(int keyPointCount)
    {
        var tour = new Tour(WellKnownUsers.SecondExplorer, "Šetnja", "Opis šetnje.", TourDifficulty.Easy, ["grad"]);
        for (var i = 0; i < keyPointCount; i++)
        {
            tour.AddKeyPoint($"Tačka {i + 1}", "Opis tačke.", "/images/tacka.jpg", Position, null, true);
        }
        return tour;
    }

    private static TourSession CreateRecentlyActiveSession(Tour tour, int completedKeyPointCount)
    {
        var session = new TourSession(Tourist, tour.Id, Position);
        session.RecordActivity(Position, DateTime.UtcNow);
        foreach (var keyPoint in tour.KeyPoints.Take(completedKeyPointCount))
        {
            session.CompleteKeyPoint(keyPoint.Id, false, DateTime.UtcNow);
        }
        return session;
    }

    [Fact]
    public void Tourist_who_has_not_purchased_the_tour_cannot_write_a_review()
    {
        var tour = CreateTourWithKeyPoints(2);
        var session = CreateRecentlyActiveSession(tour, 2);

        var writing = () => _reviewWriting.Write(tour, false, session, null, Content, DateTime.UtcNow);

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tourist_who_completed_exactly_35_percent_of_the_key_points_on_the_latest_run_cannot_write_a_review()
    {
        var tour = CreateTourWithKeyPoints(20);
        var session = CreateRecentlyActiveSession(tour, 7);

        var writing = () => _reviewWriting.Write(tour, true, session, null, Content, DateTime.UtcNow);

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tourist_who_completed_more_than_35_percent_of_the_key_points_on_the_latest_run_writes_a_review_with_that_percentage()
    {
        var tour = CreateTourWithKeyPoints(20);
        var session = CreateRecentlyActiveSession(tour, 8);

        var review = _reviewWriting.Write(tour, true, session, null, Content, DateTime.UtcNow);

        review.TourId.Should().Be(tour.Id);
        review.TouristId.Should().Be(Tourist);
        review.CompletionPercentage.Should().Be(40);
    }

    [Fact]
    public void Tourist_writes_a_review_exactly_7_days_after_the_last_activity_and_it_is_created_at_the_given_time()
    {
        var tour = CreateTourWithKeyPoints(2);
        var session = CreateRecentlyActiveSession(tour, 2);
        var now = session.LastActivityAt!.Value.AddDays(7);

        var review = _reviewWriting.Write(tour, true, session, null, Content, now);

        review.CreatedAt.Should().Be(now);
    }

    [Fact]
    public void Tourist_whose_last_activity_is_more_than_7_days_old_cannot_write_a_review()
    {
        var tour = CreateTourWithKeyPoints(2);
        var session = CreateRecentlyActiveSession(tour, 2);
        var now = session.LastActivityAt!.Value.AddDays(7).AddTicks(1);

        var writing = () => _reviewWriting.Write(tour, true, session, null, Content, now);

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tourist_who_never_started_the_tour_cannot_write_a_review()
    {
        var tour = CreateTourWithKeyPoints(2);

        var writing = () => _reviewWriting.Write(tour, true, null, null, Content, DateTime.UtcNow);

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tourist_cannot_write_a_second_review_of_the_same_tour()
    {
        var tour = CreateTourWithKeyPoints(2);
        var session = CreateRecentlyActiveSession(tour, 2);
        var existingReview = new TourReview(tour.Id, Tourist, new ReviewContent(4, "Dobro.", []), 100, DateTime.UtcNow);

        var writing = () => _reviewWriting.Write(tour, true, session, existingReview, Content, DateTime.UtcNow);

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Editing_a_review_checks_the_conditions_for_writing_again()
    {
        var tour = CreateTourWithKeyPoints(2);
        var session = CreateRecentlyActiveSession(tour, 2);
        var review = new TourReview(tour.Id, Tourist, new ReviewContent(4, "Dobro.", []), 100, DateTime.UtcNow);

        var editing = () => _reviewWriting.Edit(review, tour, true, session, Content, DateTime.UtcNow.AddDays(8));

        editing.Should().Throw<DomainException>();
        review.Rating.Should().Be(4);
    }
}
