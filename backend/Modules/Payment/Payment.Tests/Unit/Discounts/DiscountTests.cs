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
        var create = () => CreateDiscount([OwnProduct(TourId)], percent, Tomorrow, Tomorrow.AddDays(3));

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    public void Discount_with_a_percent_at_the_edge_of_1_to_99_is_created(int percent)
    {
        var discount = CreateDiscount([OwnProduct(TourId)], percent, Tomorrow, Tomorrow.AddDays(3));

        discount.Percent.Should().Be(percent);
    }

    [Theory]
    [InlineData(0, DiscountStatus.Scheduled)]
    [InlineData(1, DiscountStatus.Active)]
    [InlineData(4, DiscountStatus.Active)]
    [InlineData(5, DiscountStatus.Ended)]
    public void Discount_is_scheduled_before_its_start_active_during_its_period_and_ended_after(int daysFromToday, DiscountStatus expected)
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(3));

        discount.Status(Today.AddDays(daysFromToday)).Should().Be(expected);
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
        discount.EndedOn.Should().Be(Tomorrow);
        discount.AppliedPeriod().EndsOn.Should().Be(Today);
    }

    [Fact]
    public void Ending_a_scheduled_discount_early_is_rejected()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(3));

        var endEarly = () => discount.EndEarly(Today);

        endEarly.Should().Throw<DomainException>();
    }

    [Fact]
    public void Ending_an_already_ended_discount_early_again_is_rejected()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(10));
        discount.EndEarly(Today);

        var endEarly = () => discount.EndEarly(Today);

        endEarly.Should().Throw<DomainException>();
    }

    [Fact]
    public void Changing_a_discount_that_has_started_is_rejected()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(3));

        var update = () => discount.Update([OwnProduct(TourId)], 30, new DiscountPeriod(Tomorrow, Tomorrow.AddDays(3), Today), Today);

        update.Should().Throw<DomainException>();
    }

    [Fact]
    public void Changing_an_ended_discount_is_rejected()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(3));
        var later = Today.AddDays(10);

        var update = () => discount.Update([OwnProduct(TourId)], 30, new DiscountPeriod(later, later.AddDays(3), later), later);

        update.Should().Throw<DomainException>();
    }

    [Fact]
    public void Changing_a_scheduled_discount_replaces_its_products_percent_and_period()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(3));
        var otherTourId = Guid.NewGuid();

        discount.Update([OwnProduct(otherTourId)], 30, new DiscountPeriod(Tomorrow.AddDays(2), Tomorrow.AddDays(5), Today), Today);

        discount.Products.Should().ContainSingle(product => product.ProductEntityId == otherTourId);
        discount.Percent.Should().Be(30);
        discount.Period.StartsOn.Should().Be(Tomorrow.AddDays(2));
        discount.Period.EndsOn.Should().Be(Tomorrow.AddDays(5));
    }

    [Fact]
    public void Running_discount_has_no_sales_comparison_yet()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(5));

        discount.SalesComparison(Today).Should().BeNull();
    }

    [Fact]
    public void Ended_discount_compares_its_days_with_as_many_days_right_before_it()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(4));

        var comparison = discount.SalesComparison(Today.AddDays(5));

        comparison.Should().Be(new SalesComparison(
            new DiscountPeriod(Today, Today.AddDays(4), Today),
            new DiscountPeriod(Today.AddDays(-5), Today.AddDays(-1), Today.AddDays(-5))));
    }

    [Fact]
    public void Discount_ended_early_compares_only_the_days_it_applied()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(10));
        discount.EndEarly(Today.AddDays(3));

        var comparison = discount.SalesComparison(Today.AddDays(3));

        comparison.Should().Be(new SalesComparison(
            new DiscountPeriod(Today, Today.AddDays(2), Today),
            new DiscountPeriod(Today.AddDays(-3), Today.AddDays(-1), Today.AddDays(-3))));
    }

    [Fact]
    public void Scheduled_discount_can_be_deleted()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(3));

        var ensure = () => discount.EnsureDeletable(Today);

        ensure.Should().NotThrow();
    }

    [Fact]
    public void Deleting_a_discount_that_has_started_is_rejected()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(3));

        var ensure = () => discount.EnsureDeletable(Today);

        ensure.Should().Throw<DomainException>();
    }

    [Fact]
    public void Deleting_an_ended_discount_is_rejected()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(3));

        var ensure = () => discount.EnsureDeletable(Today.AddDays(10));

        ensure.Should().Throw<DomainException>();
    }

    [Fact]
    public void Discounts_overlap_when_they_share_a_product_and_their_periods_intersect()
    {
        var first = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(5));
        var second = CreateDiscount([OwnProduct(Guid.NewGuid()), OwnProduct(TourId)], Tomorrow.AddDays(5), Tomorrow.AddDays(8));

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
    public void Discount_ended_early_frees_its_products_from_the_day_it_was_ended()
    {
        var first = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(10));
        first.EndEarly(Today);
        var second = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(3));

        first.OverlapsWith(second).Should().BeFalse();
    }

    [Fact]
    public void Discount_ended_early_still_blocks_its_products_for_the_days_it_applied()
    {
        var first = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(10));
        first.EndEarly(Today.AddDays(2));
        var second = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(3));

        first.OverlapsWith(second).Should().BeTrue();
    }

    [Theory]
    [InlineData(25, 3000, 2250)]
    [InlineData(33, 100, 67)]
    [InlineData(99, 1, 1)]
    public void Discount_applies_its_percent_cutting_the_discount_amount_to_whole_credits(int percent, int price, int expected)
    {
        var discount = CreateDiscount([OwnProduct(TourId)], percent, Tomorrow, Tomorrow.AddDays(3));

        discount.Apply(price).Should().Be(expected);
    }

    [Fact]
    public void Buyers_are_told_about_a_discount_only_once()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Today, Today.AddDays(3));
        var now = Today.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);
        discount.MarkStartNoticeSent(now);

        var mark = () => discount.MarkStartNoticeSent(now);

        discount.StartNoticeSentAt.Should().Be(now);
        mark.Should().Throw<DomainException>();
    }

    [Fact]
    public void Buyers_are_not_told_about_a_discount_that_has_not_started()
    {
        var discount = CreateDiscount([OwnProduct(TourId)], Tomorrow, Tomorrow.AddDays(3));

        var mark = () => discount.MarkStartNoticeSent(Today.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc));

        mark.Should().Throw<DomainException>();
    }

    private static Discount CreateDiscount(List<DiscountedProduct> products, DateOnly startsOn, DateOnly endsOn)
    {
        return CreateDiscount(products, 20, startsOn, endsOn);
    }

    private static Discount CreateDiscount(List<DiscountedProduct> products, int percent, DateOnly startsOn, DateOnly endsOn)
    {
        return new Discount(WellKnownUsers.Explorer, products, percent, new DiscountPeriod(startsOn, endsOn, Today));
    }

    private static DiscountedProduct OwnProduct(Guid productEntityId)
    {
        return new DiscountedProduct(productEntityId, WellKnownUsers.Explorer);
    }
}
