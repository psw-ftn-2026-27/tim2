using System.Net;
using System.Net.Http.Json;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Application.DiscountManagement;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.DiscountManagement;

public class DiscountManagementCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/payment/discounts";

    public DiscountManagementCommandTests(PaymentApiFactory factory) : base(factory) { }

    private static DateOnly InDays(int days) => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(days);

    [Fact]
    public async Task Creating_a_discount_for_own_published_tours_saves_it_with_all_fields()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var dto = new CreateDiscountDto([TourSeed.PublishedVineyards.Id, TourSeed.PublishedMonasteries.Id], 25, InDays(20), InDays(25));
        int discountCount;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            discountCount = arrangeContext.Discounts.Count();
        }

        var response = await client.PostAsJsonAsync(Url, dto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var discountId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Discounts.Count().Should().Be(discountCount + 1);
        var discount = assertContext.Discounts.Single(discount => discount.Id == discountId);
        discount.OwnerId.Should().Be(WellKnownUsers.Explorer);
        discount.Percent.Should().Be(25);
        discount.StartsOn.Should().Be(dto.StartsOn);
        discount.EndsOn.Should().Be(dto.EndsOn);
        discount.EndedOn.Should().BeNull();
        discount.Products.Select(product => product.EntityId).Should().BeEquivalentTo(dto.ProductIds);
    }

    [Fact]
    public async Task Creating_a_discount_for_another_authors_tour_is_rejected_and_nothing_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var dto = new CreateDiscountDto([TourSeed.PublishedLakeside.Id], 25, InDays(20), InDays(25));
        int discountCount;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            discountCount = arrangeContext.Discounts.Count();
        }

        var response = await client.PostAsJsonAsync(Url, dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Discounts.Count().Should().Be(discountCount);
    }

    [Fact]
    public async Task Creating_a_discount_for_an_unpublished_tour_is_rejected_and_nothing_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var dto = new CreateDiscountDto([TourSeed.DraftOldTownWithThreeKeyPoints.Id], 25, InDays(20), InDays(25));
        int discountCount;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            discountCount = arrangeContext.Discounts.Count();
        }

        var response = await client.PostAsJsonAsync(Url, dto);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Discounts.Count().Should().Be(discountCount);
    }

    [Fact]
    public async Task Creating_a_discount_overlapping_an_existing_one_of_the_same_product_is_rejected_and_nothing_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var dto = new CreateDiscountDto([TourSeed.PublishedVineyards.Id], 25, InDays(8), InDays(12));
        int discountCount;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            discountCount = arrangeContext.Discounts.Count();
        }

        var response = await client.PostAsJsonAsync(Url, dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Discounts.Count().Should().Be(discountCount);
    }

    [Fact]
    public async Task Anonymous_user_cannot_create_a_discount()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(Url, new CreateDiscountDto([TourSeed.PublishedVineyards.Id], 25, InDays(20), InDays(25)));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_create_a_discount()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(Url, new CreateDiscountDto([TourSeed.PublishedVineyards.Id], 25, InDays(20), InDays(25)));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Changing_a_scheduled_discount_saves_its_new_products_percent_and_period()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var discountId = DiscountSeed.ExplorerScheduledVineyards.Id;
        var dto = new UpdateDiscountDto([TourSeed.PublishedVineyards.Id, TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Id], 40, InDays(12), InDays(14));

        var response = await client.PutAsJsonAsync($"{Url}/{discountId}", dto);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var discount = assertContext.Discounts.Single(discount => discount.Id == discountId);
        discount.Percent.Should().Be(40);
        discount.StartsOn.Should().Be(dto.StartsOn);
        discount.EndsOn.Should().Be(dto.EndsOn);
        discount.Products.Select(product => product.EntityId).Should().BeEquivalentTo(dto.ProductIds);
    }

    [Fact]
    public async Task Changing_an_active_discount_is_rejected_and_it_stays_as_it_was()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = DiscountSeed.ExplorerActiveMonasteries;
        var dto = new UpdateDiscountDto([TourSeed.PublishedMonasteries.Id], 40, InDays(12), InDays(14));

        var response = await client.PutAsJsonAsync($"{Url}/{seeded.Id}", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var discount = assertContext.Discounts.Single(discount => discount.Id == seeded.Id);
        discount.Percent.Should().Be(seeded.Percent);
        discount.StartsOn.Should().Be(seeded.StartsOn);
    }

    [Fact]
    public async Task Changing_another_owners_discount_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var dto = new UpdateDiscountDto([TourSeed.PublishedVineyards.Id], 40, InDays(12), InDays(14));

        var response = await client.PutAsJsonAsync($"{Url}/{DiscountSeed.SecondExplorerScheduledLakeside.Id}", dto);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Deleting_a_scheduled_discount_removes_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var discountId = DiscountSeed.ExplorerScheduledVineyards.Id;

        var response = await client.DeleteAsync($"{Url}/{discountId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Discounts.Any(discount => discount.Id == discountId).Should().BeFalse();
    }

    [Fact]
    public async Task Deleting_an_active_discount_is_rejected_and_it_remains()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var discountId = DiscountSeed.ExplorerActiveMonasteries.Id;

        var response = await client.DeleteAsync($"{Url}/{discountId}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Discounts.Any(discount => discount.Id == discountId).Should().BeTrue();
    }

    [Fact]
    public async Task Ending_an_active_discount_early_records_the_day_it_ended()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var discountId = DiscountSeed.ExplorerActiveMonasteries.Id;

        var response = await client.PostAsync($"{Url}/{discountId}/end", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Discounts.Single(discount => discount.Id == discountId).EndedOn.Should().Be(InDays(0));
    }

    [Fact]
    public async Task Ending_a_scheduled_discount_early_is_rejected_and_it_stays_scheduled()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var discountId = DiscountSeed.ExplorerScheduledVineyards.Id;

        var response = await client.PostAsync($"{Url}/{discountId}/end", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Discounts.Single(discount => discount.Id == discountId).EndedOn.Should().BeNull();
    }
}
