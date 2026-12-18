using Exploration.Domain.TourSessions;
using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourReviews;

// Writing and editing a review both require the same conditions (P4), checked on the tourist's latest
// session of the tour: a purchase (P1), more than 35% of the key points completed (P2) and activity
// within the last 7 days (P3). The current time is a parameter, so the 7-day rule can be tested.
public sealed class TourReviewWriting
{
    private const double MinCompletionPercentage = 35;
    private static readonly TimeSpan MaxTimeSinceLastActivity = TimeSpan.FromDays(7);

    public TourReview Write(Tour tour, bool isPurchased, TourSession? lastSession, TourReview? existingReview,
        ReviewContent content, DateTime now)
    {
        if (existingReview is not null)
        {
            throw new DomainException("You have already reviewed this tour. Edit your review instead.");
        }

        var completionPercentage = EnsureCanReview(tour, isPurchased, lastSession, now);

        // EnsureCanReview rejects a missing session, so the reviewer is the tourist of the latest session.
        return new TourReview(tour.Id, lastSession!.TouristId, content, completionPercentage, now);
    }

    public void Edit(TourReview review, Tour tour, bool isPurchased, TourSession? lastSession,
        ReviewContent content, DateTime now)
    {
        EnsureCanReview(tour, isPurchased, lastSession, now);

        review.Edit(content, now);
    }

    private static double EnsureCanReview(Tour tour, bool isPurchased, TourSession? lastSession, DateTime now)
    {
        if (!isPurchased)
        {
            throw new DomainException("You can review only a tour you have purchased.");
        }
        if (lastSession is null)
        {
            throw new DomainException("You can review only a tour you have started.");
        }

        var completionPercentage = CompletionPercentage(tour, lastSession);
        if (completionPercentage <= MinCompletionPercentage)
        {
            throw new DomainException($"You can review the tour only after completing more than {MinCompletionPercentage}% of its key points on your latest run.");
        }

        // A session without any recorded activity counts as no activity.
        if (lastSession.LastActivityAt is null || now - lastSession.LastActivityAt.Value > MaxTimeSinceLastActivity)
        {
            throw new DomainException($"You can review the tour only within {MaxTimeSinceLastActivity.Days} days of your last activity on it.");
        }

        return completionPercentage;
    }

    private static double CompletionPercentage(Tour tour, TourSession session)
    {
        if (tour.KeyPoints.Count == 0)
        {
            return 0;
        }

        return session.CompletedKeyPoints.Count * 100.0 / tour.KeyPoints.Count;
    }
}
