using FluentAssertions;
using Payment.Domain.Discounts;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.Discounts;

public class DiscountSchedulingTests
{
    private static readonly DateOnly Today = new(2026, 5, 10);
    private static readonly Guid TourId = Guid.NewGuid();

    [Fact]
    public void Discount_overlapping_another_discount_of_the_owner_is_rejected()
    {
        var existing = CreateDiscount(Today.AddDays(1), Today.AddDays(5));
        var discount = CreateDiscount(Today.AddDays(3), Today.AddDays(8));

        var ensure = () => new DiscountScheduling().EnsureNoOverlap(discount, [existing]);

        ensure.Should().Throw<DomainException>();
    }

    [Fact]
    public void Discount_is_not_compared_with_itself_when_it_is_changed()
    {
        var discount = CreateDiscount(Today.AddDays(1), Today.AddDays(5));

        var ensure = () => new DiscountScheduling().EnsureNoOverlap(discount, [discount]);

        ensure.Should().NotThrow();
    }

    [Fact]
    public void Discount_in_a_free_period_is_accepted()
    {
        var existing = CreateDiscount(Today.AddDays(1), Today.AddDays(5));
        var discount = CreateDiscount(Today.AddDays(6), Today.AddDays(8));

        var ensure = () => new DiscountScheduling().EnsureNoOverlap(discount, [existing]);

        ensure.Should().NotThrow();
    }

    private static Discount CreateDiscount(DateOnly startsOn, DateOnly endsOn)
    {
        return new Discount(WellKnownUsers.Explorer, [new DiscountedProduct(TourId, WellKnownUsers.Explorer)], 20, startsOn, endsOn, Today);
    }
}
