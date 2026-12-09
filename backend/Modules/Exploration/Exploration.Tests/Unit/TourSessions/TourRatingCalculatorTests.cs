using Exploration.Application.TourStatistics;
using Exploration.Infrastructure.Persistence.TourSessions;
using FluentAssertions;
using Xunit;

namespace Exploration.Tests.Unit.TourSessions;

public class TourRatingCalculatorTests
{
    [Fact]
    public void Ratings_from_november_to_february_average_each_month_separately_and_all_ratings_together()
    {
        List<TourStatisticsReviewRow> reviews =
        [
            new(5, new DateTime(2025, 11, 12, 0, 0, 0, DateTimeKind.Utc)),
            new(5, new DateTime(2025, 11, 14, 9, 30, 0, DateTimeKind.Utc)),
            new(2, new DateTime(2025, 11, 30, 23, 59, 59, DateTimeKind.Utc)),
            new(1, new DateTime(2026, 1, 20, 12, 0, 0, DateTimeKind.Utc))
        ];

        var ratings = TourRatingCalculator.Calculate(reviews,
            new DateTime(2025, 11, 10, 8, 0, 0, DateTimeKind.Utc), new DateTime(2026, 2, 3, 17, 0, 0, DateTimeKind.Utc));

        ratings.MonthlyRatings.Should().Equal(
            new TourStatisticsMonthlyRatingDto(2025, 11, 4),
            new TourStatisticsMonthlyRatingDto(2025, 12, null),
            new TourStatisticsMonthlyRatingDto(2026, 1, 1),
            new TourStatisticsMonthlyRatingDto(2026, 2, null));
        ratings.AverageRating.Should().Be(3.25);
    }
}
