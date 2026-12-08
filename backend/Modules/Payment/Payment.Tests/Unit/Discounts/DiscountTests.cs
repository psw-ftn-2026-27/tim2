using FluentAssertions;
using Payment.Domain.Discounts;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.Discounts;

public class DiscountTests
{
    private static readonly DateOnly Today = new(2026, 5, 10);
    private static readonly DateOnly Tomorrow = Today.AddDays(1);
    private static readonly Guid TourId = Guid.NewGuid();

    [Fact]
    public void Discount_cannot_include_a_product_owned_by_someone_else()
    {
        var create = () => CreateDiscount([new DiscountedProduct(TourId, WellKnownUsers.SecondExplorer)], Tomorrow, Tomorrow.AddDays(3));

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Discount_without_products_is_rejected()
    {
        var create = () => CreateDiscount([], Tomorrow, Tomorrow.AddDays(3));

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Discount_listing_the_same_product_twice_is_rejected()
    {
        var create = () => CreateDiscount([OwnProduct(TourId), OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(3));

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Discount_with_a_percent_outside_1_to_99_is_rejected(int percent)
    {
        var create = () => new Discount(WellKnownUsers.Explorer, [OwnProduct(TourId)], percent, Tomorrow, Tomorrow.AddDays(3), Today);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Discount_starting_in_the_past_is_rejected()
    {
        var create = () => CreateDiscount([OwnProduct(TourId)], Today.AddDays(-1), Tomorrow);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Discount_ending_before_it_starts_is_rejected()
    {
        var create = () => CreateDiscount([OwnProduct(TourId)], Tomorrow.AddDays(3), Tomorrow);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Discount_longer_than_two_weeks_is_rejected()
    {
        var create = () => CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(14));

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Discount_of_exactly_two_weeks_is_created()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(13));

        discount.EndsOn.Should().Be(Tomorrow.AddDays(13));
    }

    [Fact]
    public void Discount_is_scheduled_before_its_start_active_during_its_period_and_ended_after()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(3));

        discount.Status(Today).Should().Be(DiscountStatus.Scheduled);
        discount.Status(Tomorrow).Should().Be(DiscountStatus.Active);
        discount.Status(Tomorrow.AddDays(3)).Should().Be(DiscountStatus.Active);
        discount.Status(Tomorrow.AddDays(4)).Should().Be(DiscountStatus.Ended);
    }

    [Fact]
    public void Discount_that_starts_today_is_active_today()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Today, Tomorrow);

        discount.Status(Today).Should().Be(DiscountStatus.Active);
    }

    [Fact]
    public void Ending_an_active_discount_early_ends_it_the_same_day()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(10));

        discount.EndEarly(Tomorrow);

        discount.Status(Tomorrow).Should().Be(DiscountStatus.Ended);
        discount.PeriodEnd().Should().Be(Tomorrow);
    }

    [Fact]
    public void Ending_a_scheduled_discount_early_is_rejected()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(3));

        var endEarly = () => discount.EndEarly(Today);

        endEarly.Should().Throw<DomainException>();
    }

    [Fact]
    public void Changing_a_discount_that_has_started_is_rejected()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(3));

        var update = () => discount.Update([OwnProduct(TourId)], 30, Tomorrow, Tomorrow.AddDays(3), Today);

        update.Should().Throw<DomainException>();
    }

    [Fact]
    public void Changing_a_scheduled_discount_replaces_its_products_percent_and_period()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(3));
        var otherTourId = Guid.NewGuid();

        discount.Update([OwnProduct(otherTourId)], 30, Tomorrow.AddDays(2), Tomorrow.AddDays(5), Today);

        discount.Products.Should().ContainSingle(product => product.EntityId == otherTourId);
        discount.Percent.Should().Be(30);
        discount.StartsOn.Should().Be(Tomorrow.AddDays(2));
        discount.EndsOn.Should().Be(Tomorrow.AddDays(5));
    }

    [Fact]
    public void Duration_counts_the_days_from_the_start_to_the_end_including_both()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(6));

        discount.DurationDays().Should().Be(7);
    }

    [Fact]
    public void Duration_of_a_discount_ended_early_stops_on_the_day_it_ended()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(10));

        discount.EndEarly(Today.AddDays(2));

        discount.DurationDays().Should().Be(3);
    }

    [Fact]
    public void Applying_the_discount_rounds_the_price_down_to_a_whole_number()
    {
        var discount = new Discount(WellKnownUsers.Explorer, [OwnProduct(TourId)], 15, Tomorrow, Tomorrow.AddDays(3), Today);

        discount.Apply(999).Should().Be(850);
    }

    [Fact]
    public void Discounts_overlap_when_they_share_a_product_and_their_periods_intersect()
    {
        var first = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(5));
        var second = CreateDiscount([OwnProduct(TourId)], Tomorrow.AddDays(5), Tomorrow.AddDays(8));

        first.OverlapsWith(second).Should().BeTrue();
    }

    [Fact]
    public void Discounts_with_different_products_do_not_overlap()
    {
        var first = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(5));
        var second = CreateDiscount([OwnProduct(Guid.NewGuid())], Tomorrow, Tomorrow.AddDays(5));

        first.OverlapsWith(second).Should().BeFalse();
    }

    [Fact]
    public void Discounts_in_separate_periods_do_not_overlap()
    {
        var first = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(5));
        var second = CreateDiscount([OwnProduct(TourId)], Tomorrow.AddDays(6), Tomorrow.AddDays(8));

        first.OverlapsWith(second).Should().BeFalse();
    }

    [Fact]
    public void Discount_ended_early_frees_its_products_for_a_discount_after_its_end()
    {
        var first = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(10));
        first.EndEarly(Today);
        var second = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(3));

        first.OverlapsWith(second).Should().BeFalse();
    }

    private static Discount CreateDiscount(List<DiscountedProduct> products, DateOnly startsOn, DateOnly endsOn)
    {
        return new Discount(WellKnownUsers.Explorer, products, 20, startsOn, endsOn, Today);
    }

    private static DiscountedProduct OwnProduct(Guid entityId)
    {
        return new DiscountedProduct(entityId, WellKnownUsers.Explorer);
    }
}
