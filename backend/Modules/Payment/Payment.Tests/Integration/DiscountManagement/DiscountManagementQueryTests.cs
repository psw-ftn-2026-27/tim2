using System.Net.Http.Json;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Application.DiscountManagement;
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
    public async Task An_ended_discount_shows_the_sales_during_it_and_in_the_same_number_of_days_before_while_other_discounts_show_none()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var ended = DiscountSeed.ExplorerEndedEarlyBridges;
        var purchasesDuring = TourPurchaseTokenSeed.All.Count(token => token.TourId == TourSeed.PublishedBridgesWithTwoKeyPoints.Id);

        var discounts = (await client.GetFromJsonAsync<List<DiscountDto>>("/api/payment/discounts", JsonOptions))!;

        var endedDto = discounts.Single(discount => discount.Id == ended.Id);
        endedDto.SalesDuring.Should().Be(purchasesDuring);
        endedDto.SalesBefore.Should().Be(0);
        var scheduledDto = discounts.Single(discount => discount.Id == DiscountSeed.ExplorerScheduledVineyards.Id);
        scheduledDto.SalesDuring.Should().BeNull();
        scheduledDto.SalesBefore.Should().BeNull();
    }
}
