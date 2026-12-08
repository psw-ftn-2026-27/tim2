using System.Net.Http.Json;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Application.DiscountManagement;
using Payment.Application.Discounts;
using Payment.Domain.Discounts;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.DiscountManagement;

public class DiscountManagementQueryTests : BaseIntegrationTest
{
    public DiscountManagementQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task My_discounts_return_the_owners_discounts_with_statuses_and_tour_names_and_not_other_peoples()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var discounts = (await client.GetFromJsonAsync<List<DiscountDto>>("/api/payment/discounts", JsonOptions))!;

        discounts.Select(discount => discount.Id).Should().Contain([
            DiscountSeed.ExplorerScheduledVineyards.Id,
            DiscountSeed.ExplorerActiveMonasteries.Id,
            DiscountSeed.ExplorerEndedEarlyBridges.Id
        ]);
        discounts.Select(discount => discount.Id).Should().NotContain(DiscountSeed.SecondExplorerScheduledLakeside.Id);
        var scheduled = discounts.Single(discount => discount.Id == DiscountSeed.ExplorerScheduledVineyards.Id);
        scheduled.Status.Should().Be(DiscountStatus.Scheduled);
        scheduled.Products.Should().ContainSingle(product => product.Name == TourSeed.PublishedVineyards.Name);
        discounts.Single(discount => discount.Id == DiscountSeed.ExplorerActiveMonasteries.Id).Status.Should().Be(DiscountStatus.Active);
        discounts.Single(discount => discount.Id == DiscountSeed.ExplorerEndedEarlyBridges.Id).Status.Should().Be(DiscountStatus.Ended);
    }

    [Fact]
    public async Task My_discounts_show_the_last_day_each_one_applies()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var endedEarly = DiscountSeed.ExplorerEndedEarlyBridges;
        var scheduled = DiscountSeed.ExplorerScheduledVineyards;

        var discounts = (await client.GetFromJsonAsync<List<DiscountDto>>("/api/payment/discounts", JsonOptions))!;

        discounts.Single(discount => discount.Id == endedEarly.Id).LastDay.Should().Be(endedEarly.AppliedPeriod().EndsOn);
        discounts.Single(discount => discount.Id == scheduled.Id).LastDay.Should().Be(scheduled.Period.EndsOn);
    }

    [Fact]
    public async Task An_ended_discount_shows_the_sales_during_it_and_in_the_same_number_of_days_before_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var ended = DiscountSeed.ExplorerEndedEarlyBridges;
        var comparison = ended.SalesComparison(DiscountCalendar.Today())!;
        var bridgesPurchaseDays = TourPurchaseTokenSeed.All
            .Where(token => token.TourId == TourSeed.PublishedBridgesWithTwoKeyPoints.Id)
            .Select(token => DateOnly.FromDateTime(token.PurchasedAt))
            .ToList();

        var discounts = (await client.GetFromJsonAsync<List<DiscountDto>>("/api/payment/discounts", JsonOptions))!;

        discounts.Single(discount => discount.Id == ended.Id).Sales.Should().Be(new DiscountSalesDto(
            bridgesPurchaseDays.Count(day => comparison.During.StartsOn <= day && day <= comparison.During.EndsOn),
            bridgesPurchaseDays.Count(day => comparison.Before.StartsOn <= day && day <= comparison.Before.EndsOn)));
    }

    [Fact]
    public async Task A_discount_that_has_not_ended_shows_no_sales()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var discounts = (await client.GetFromJsonAsync<List<DiscountDto>>("/api/payment/discounts", JsonOptions))!;

        discounts.Single(discount => discount.Id == DiscountSeed.ExplorerActiveMonasteries.Id).Sales.Should().BeNull();
    }
}
