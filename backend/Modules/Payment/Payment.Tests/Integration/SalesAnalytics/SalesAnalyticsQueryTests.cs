using System.Net;
using System.Net.Http.Json;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Application.Discounts;
using Payment.Application.SalesAnalytics;
using Payment.Domain.SalesAnalytics;
using Payment.Domain.TourPurchaseTokens;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.SalesAnalytics;

// The period below is the last ten days, which hold every seeded purchase and refund except those
// around TourPurchaseTokenSeed.AnalyticsDay, kept for the tests of a day's edges.
// The second explorer authored most of the sold tours, the refunded ones among them.
public class SalesAnalyticsQueryTests : BaseIntegrationTest
{
    private static readonly Guid Author = WellKnownUsers.SecondExplorer;
    private static readonly DateOnly From = DiscountCalendar.Today().AddDays(-10);
    private static readonly DateOnly To = DiscountCalendar.Today();
    private static readonly string PeriodQuery = $"from={From:yyyy-MM-dd}&to={To:yyyy-MM-dd}";

    public SalesAnalyticsQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_sees_earnings_sales_refunds_refunded_share_and_average_paid_price_of_their_tours()
    {
        var client = AuthorsClient();
        var purchases = PurchasesOfToursBy(Author);
        var kept = purchases.Where(purchase => purchase.RefundedAt is null).ToList();
        var refunded = purchases.Count(purchase => purchase.RefundedAt is not null);

        var analytics = (await client.GetFromJsonAsync<SalesAnalyticsDto>($"/api/payment/sales-analytics?{PeriodQuery}", JsonOptions))!;

        analytics.SalesCount.Should().Be(purchases.Count);
        analytics.RefundsCount.Should().Be(refunded);
        analytics.Earnings.Should().Be(kept.Sum(purchase => Earned(purchase)));
        analytics.RefundedPercent.Should().Be(Math.Round(100.0 * refunded / purchases.Count, 1));
        analytics.AveragePaidPrice.Should().Be(Math.Round((double)kept.Sum(purchase => Earned(purchase)) / kept.Count, 2));
    }

    [Fact]
    public async Task Author_does_not_see_sales_of_tours_made_by_someone_else()
    {
        var client = AuthorsClient();
        var othersTour = TourSeed.PublishedBridgesWithTwoKeyPoints;

        var analytics = (await client.GetFromJsonAsync<SalesAnalyticsDto>($"/api/payment/sales-analytics?{PeriodQuery}", JsonOptions))!;

        othersTour.AuthorId.Should().NotBe(Author);
        analytics.TopTours.Should().NotContain(tour => tour.TourId == othersTour.Id);
        analytics.SalesCount.Should().Be(PurchasesOfToursBy(Author).Count);
    }

    [Fact]
    public async Task Chart_has_every_day_of_the_period_with_that_days_sales_earnings_and_refunds()
    {
        var client = AuthorsClient();
        var purchases = PurchasesOfToursBy(Author);
        var day = DateOnly.FromDateTime(TourPurchaseTokenSeed.ThirdExplorersRefundedMountain.PurchasedAt);
        var boughtThatDay = purchases.Where(purchase => DateOnly.FromDateTime(purchase.PurchasedAt) == day).ToList();

        var analytics = (await client.GetFromJsonAsync<SalesAnalyticsDto>($"/api/payment/sales-analytics?{PeriodQuery}", JsonOptions))!;

        analytics.Days.Select(chartDay => chartDay.Day).Should().Equal(new SalesPeriod(From, To).Days());
        analytics.Days.Single(chartDay => chartDay.Day == day).Should().Be(new DailySalesDto(
            day,
            boughtThatDay.Where(purchase => purchase.RefundedAt is null).Sum(purchase => Earned(purchase)),
            boughtThatDay.Count,
            purchases.Count(purchase => purchase.RefundedAt is not null && DateOnly.FromDateTime(purchase.RefundedAt.Value) == day)));
    }

    [Fact]
    public async Task Best_selling_tour_is_the_one_with_the_most_purchases_not_refunded()
    {
        // The first explorer's bridges tour sold the most of all their tours, with no tie.
        var author = WellKnownUsers.Explorer;
        var client = Factory.CreateClientFor(author, "explorer");
        var bestSelling = PurchasesOfToursBy(author)
            .Where(purchase => purchase.RefundedAt is null)
            .GroupBy(purchase => purchase.TourId)
            .MaxBy(tour => tour.Count())!;

        var analytics = (await client.GetFromJsonAsync<SalesAnalyticsDto>($"/api/payment/sales-analytics?{PeriodQuery}", JsonOptions))!;

        analytics.TopTours.First().TourId.Should().Be(bestSelling.Key);
        analytics.TopTours.First().KeptCount.Should().Be(bestSelling.Count());
    }

    [Fact]
    public async Task Sales_are_split_into_the_price_ranges_the_author_gives()
    {
        var client = AuthorsClient();
        var kept = PurchasesOfToursBy(Author).Where(purchase => purchase.RefundedAt is null).ToList();
        var cheap = kept.Where(purchase => Earned(purchase) <= 1000).ToList();
        var expensive = kept.Where(purchase => Earned(purchase) > 1000).ToList();

        var analytics = (await client.GetFromJsonAsync<SalesAnalyticsDto>(
            $"/api/payment/sales-analytics?{PeriodQuery}&ranges[0].from=0&ranges[0].to=1000&ranges[1].from=1001&ranges[1].to=1000000", JsonOptions))!;

        analytics.PriceRanges.Should().Equal(
            new PriceRangeSalesDto(0, 1000, cheap.Count, cheap.Sum(purchase => Earned(purchase))),
            new PriceRangeSalesDto(1001, 1000000, expensive.Count, expensive.Sum(purchase => Earned(purchase))));
    }

    [Fact]
    public async Task Sales_are_split_by_tour_duration_which_is_the_shortest_transport_time()
    {
        var client = AuthorsClient();
        var keptWithGroup = PurchasesOfToursBy(Author)
            .Where(purchase => purchase.RefundedAt is null)
            .Select(purchase => (Price: Earned(purchase), Group: DurationGroup.For(TourSeed.All.Single(tour => tour.Id == purchase.TourId).TransportTimes.Min(time => time.Minutes))))
            .ToList();

        var analytics = (await client.GetFromJsonAsync<SalesAnalyticsDto>($"/api/payment/sales-analytics?{PeriodQuery}", JsonOptions))!;

        analytics.Durations.Should().Equal(DurationGroup.All.Select(group => new DurationSalesDto(
            group.MinMinutes,
            group.MaxMinutes,
            keptWithGroup.Count(sale => sale.Group == group),
            keptWithGroup.Where(sale => sale.Group == group).Sum(sale => sale.Price))));
    }

    [Fact]
    public async Task Picking_a_day_shows_the_authors_tours_bought_that_day()
    {
        var author = WellKnownUsers.Explorer;
        var client = Factory.CreateClientFor(author, "explorer");
        var day = DateOnly.FromDateTime(TourPurchaseTokenSeed.WealthyBuyersBridgesDuringEndedDiscount.PurchasedAt);

        var tours = (await client.GetFromJsonAsync<List<TourSalesDto>>($"/api/payment/sales-analytics/days/{day:yyyy-MM-dd}", JsonOptions))!;

        tours.Select(tour => tour.TourId).Should().Equal(
            PurchasesOfToursBy(author).Where(bought => DateOnly.FromDateTime(bought.PurchasedAt) == day).Select(bought => bought.TourId).Distinct());
    }

    [Fact]
    public async Task Period_ending_before_it_starts_is_rejected()
    {
        var client = AuthorsClient();

        var response = await client.GetAsync($"/api/payment/sales-analytics?from={To:yyyy-MM-dd}&to={From:yyyy-MM-dd}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Period_without_sales_has_zeros_everywhere_and_a_chart_of_empty_days()
    {
        var client = AuthorsClient();
        var from = DiscountCalendar.Today().AddDays(-100);
        var to = from.AddDays(10);

        var analytics = (await client.GetFromJsonAsync<SalesAnalyticsDto>($"/api/payment/sales-analytics?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}", JsonOptions))!;

        analytics.Earnings.Should().Be(0);
        analytics.SalesCount.Should().Be(0);
        analytics.RefundsCount.Should().Be(0);
        analytics.RefundedPercent.Should().Be(0);
        analytics.AveragePaidPrice.Should().Be(0);
        analytics.TopTours.Should().BeEmpty();
        analytics.Days.Should().Equal(new SalesPeriod(from, to).Days().Select(day => new DailySalesDto(day, 0, 0, 0)));
    }

    [Fact]
    public async Task Purchase_half_an_hour_before_the_day_ends_counts_on_that_day_and_one_at_the_next_midnight_does_not()
    {
        var client = AuthorsClient();
        var day = TourPurchaseTokenSeed.AnalyticsDay;
        var late = TourPurchaseTokenSeed.LakesideLateOnAnalyticsDay;

        var analytics = (await client.GetFromJsonAsync<SalesAnalyticsDto>($"/api/payment/sales-analytics?from={day:yyyy-MM-dd}&to={day:yyyy-MM-dd}", JsonOptions))!;

        analytics.SalesCount.Should().Be(1);
        analytics.TopTours.Should().ContainSingle().Which.TourId.Should().Be(late.TourId);
        analytics.Days.Should().ContainSingle().Which.Should().Be(new DailySalesDto(day, late.Price, 1, 1));
    }

    [Fact]
    public async Task Refund_made_in_the_period_counts_even_when_its_purchase_was_made_before_the_period()
    {
        var client = AuthorsClient();
        var day = TourPurchaseTokenSeed.AnalyticsDay;
        var refunded = TourPurchaseTokenSeed.FortressBoughtBeforeAndRefundedOnAnalyticsDay;

        var analytics = (await client.GetFromJsonAsync<SalesAnalyticsDto>($"/api/payment/sales-analytics?from={day:yyyy-MM-dd}&to={day:yyyy-MM-dd}", JsonOptions))!;

        DateOnly.FromDateTime(refunded.PurchasedAt).Should().BeBefore(day);
        analytics.RefundsCount.Should().Be(1);
        analytics.TopTours.Should().NotContain(tour => tour.TourId == refunded.TourId);
    }

    [Fact]
    public async Task Tour_bought_with_a_coupon_earns_its_price_after_the_coupon()
    {
        var client = AuthorsClient();
        var withCoupon = TourPurchaseTokenSeed.ThirdExplorersFortressWithCoupon;
        var keptOfThatTour = PurchasesOfToursBy(Author)
            .Where(purchase => purchase.TourId == withCoupon.TourId && purchase.RefundedAt is null)
            .ToList();

        var analytics = (await client.GetFromJsonAsync<SalesAnalyticsDto>($"/api/payment/sales-analytics?{PeriodQuery}", JsonOptions))!;

        analytics.TopTours.Single(tour => tour.TourId == withCoupon.TourId).Earnings
            .Should().Be(keptOfThatTour.Sum(purchase => purchase.Price) - withCoupon.CouponDiscount!.Value);
    }

    [Fact]
    public async Task Price_range_starting_below_zero_is_rejected()
    {
        var client = AuthorsClient();

        var response = await client.GetAsync($"/api/payment/sales-analytics?{PeriodQuery}&ranges[0].from=-1&ranges[0].to=100");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Administrator_cannot_see_sales_analytics()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/payment/sales-analytics?{PeriodQuery}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private HttpClient AuthorsClient()
    {
        return Factory.CreateClientFor(Author, "explorer");
    }

    // What a purchase earns the author: its price after the coupon. The part a gift card paid counts.
    private static int Earned(TourPurchaseToken purchase)
    {
        return purchase.Price - (purchase.CouponDiscount ?? 0);
    }

    // The purchases of the author's tours made in the period of these tests.
    private static List<TourPurchaseToken> PurchasesOfToursBy(Guid author)
    {
        return TourPurchaseTokenSeed.All
            .Where(purchase => TourSeed.All.Single(tour => tour.Id == purchase.TourId).AuthorId == author)
            .Where(purchase => DateOnly.FromDateTime(purchase.PurchasedAt) >= From && DateOnly.FromDateTime(purchase.PurchasedAt) <= To)
            .ToList();
    }
}
