using Exploration.Contracts;
using Payment.Application.TourPurchaseTokens;
using Payment.Domain.SalesAnalytics;

namespace Payment.Application.SalesAnalytics;

public sealed class SalesAnalyticsQueries
{
    private const int TopTourCount = 5;

    private readonly ITourPurchaseTokenReadRepository _tokenReadRepository;
    private readonly IExplorationApi _explorationApi;

    public SalesAnalyticsQueries(ITourPurchaseTokenReadRepository tokenReadRepository, IExplorationApi explorationApi)
    {
        _tokenReadRepository = tokenReadRepository;
        _explorationApi = explorationApi;
    }

    // The sales of the author's own tours only.
    public async Task<SalesAnalyticsDto> GetAnalyticsAsync(Guid authorId, DateOnly from, DateOnly to, List<PriceRangeDto> priceRanges)
    {
        var period = new SalesPeriod(from, to);
        var ranges = priceRanges.Select(range => new PriceRange(range.From, range.To)).ToList();
        var durations = await _explorationApi.GetTourDurationsByAuthorAsync(authorId);
        var tourIds = durations.Select(duration => duration.TourId).ToList();

        var activeDays = await _tokenReadRepository.GetDailySalesAsync(period, tourIds);
        var tours = await _tokenReadRepository.GetTourSalesAsync(period, tourIds);
        var prices = await _tokenReadRepository.GetKeptSalesByPriceAsync(period, tourIds);

        var salesCount = tours.Sum(tour => tour.SalesCount);
        var keptCount = tours.Sum(tour => tour.KeptCount);
        var earnings = tours.Sum(tour => tour.Earnings);

        return new SalesAnalyticsDto(
            earnings,
            salesCount,
            activeDays.Sum(day => day.RefundsCount),
            salesCount == 0 ? 0 : Math.Round(100.0 * (salesCount - keptCount) / salesCount, 1),
            keptCount == 0 ? 0 : Math.Round((double)earnings / keptCount, 2),
            EveryDay(period, activeDays),
            tours.Where(tour => tour.KeptCount > 0).Take(TopTourCount).ToList(),
            ranges.Select(range => SalesIn(range, prices)).ToList(),
            DurationGroup.All.Select(group => SalesIn(group, tours, durations)).ToList());
    }

    // The author's tours bought on one day, for the day the author picks on the chart.
    public async Task<List<TourSalesDto>> GetDaySalesAsync(Guid authorId, DateOnly day)
    {
        var durations = await _explorationApi.GetTourDurationsByAuthorAsync(authorId);

        return await _tokenReadRepository.GetTourSalesAsync(
            new SalesPeriod(day, day),
            durations.Select(duration => duration.TourId).ToList());
    }

    // The chart shows every day of the period, also those without sales.
    private static List<DailySalesDto> EveryDay(SalesPeriod period, List<DailySalesDto> activeDays)
    {
        return period.Days()
            .Select(day => activeDays.SingleOrDefault(active => active.Day == day) ?? new DailySalesDto(day, 0, 0, 0))
            .ToList();
    }

    private static PriceRangeSalesDto SalesIn(PriceRange range, List<PriceSalesDto> prices)
    {
        var inRange = prices.Where(price => range.Contains(price.Price)).ToList();

        return new PriceRangeSalesDto(
            range.From,
            range.To,
            inRange.Sum(price => price.KeptCount),
            inRange.Sum(price => price.Price * price.KeptCount));
    }

    // A tour without a duration is in no group.
    private static DurationSalesDto SalesIn(DurationGroup group, List<TourSalesDto> tours, List<TourDuration> durations)
    {
        var inGroup = tours
            .Where(tour => durations.Any(duration => duration.TourId == tour.TourId && duration.Minutes is { } minutes && DurationGroup.For(minutes) == group))
            .ToList();

        return new DurationSalesDto(
            group.MinMinutes,
            group.MaxMinutes,
            inGroup.Sum(tour => tour.KeptCount),
            inGroup.Sum(tour => tour.Earnings));
    }
}
