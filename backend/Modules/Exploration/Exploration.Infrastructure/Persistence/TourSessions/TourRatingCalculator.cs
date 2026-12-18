using Exploration.Application.TourStatistics;

namespace Exploration.Infrastructure.Persistence.TourSessions;

// Averages the ratings of one tour's reviews, overall and per month; months are taken in UTC.
internal static class TourRatingCalculator
{
    // The overall average is the average of all ratings, not of the monthly averages (P4), and null when there are none.
    public static TourRatingStatistics Calculate(List<TourStatisticsReviewRow> reviews, DateTime firstMonth, DateTime lastMonth)
    {
        var averageRating = reviews.Count == 0 ? (double?)null : reviews.Average(review => review.Rating);
        return new TourRatingStatistics(averageRating, MonthlyRatings(reviews, firstMonth, lastMonth));
    }

    // Every month from the first to the last, both included, in chronological order. A review belongs to the
    // month it was left in (P2), and a month without reviews has no value, never 0 (P3).
    private static List<TourStatisticsMonthlyRatingDto> MonthlyRatings(List<TourStatisticsReviewRow> reviews,
        DateTime firstMonth, DateTime lastMonth)
    {
        var monthlyRatings = new List<TourStatisticsMonthlyRatingDto>();
        var month = new DateTime(firstMonth.Year, firstMonth.Month, 1);
        var end = new DateTime(lastMonth.Year, lastMonth.Month, 1);
        while (month <= end)
        {
            var ratings = reviews
                .Where(review => review.CreatedAt.Year == month.Year && review.CreatedAt.Month == month.Month)
                .Select(review => review.Rating)
                .ToList();
            monthlyRatings.Add(new TourStatisticsMonthlyRatingDto(month.Year, month.Month,
                ratings.Count == 0 ? null : ratings.Average()));
            month = month.AddMonths(1);
        }

        return monthlyRatings;
    }
}

internal sealed record TourRatingStatistics(double? AverageRating, List<TourStatisticsMonthlyRatingDto> MonthlyRatings);
