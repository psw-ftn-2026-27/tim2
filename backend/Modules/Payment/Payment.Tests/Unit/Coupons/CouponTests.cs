using FluentAssertions;
using Payment.Domain.Coupons;
using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.Coupons;

public class CouponTests
{
    private static readonly DateTime Now = new(2026, 5, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Tomorrow = new(2026, 5, 11);

    [Fact]
    public void Coupon_cannot_be_bound_to_a_product_owned_by_someone_else()
    {
        var create = () => new Coupon(WellKnownUsers.Explorer, Guid.NewGuid(), WellKnownUsers.SecondExplorer, 20, Tomorrow, Now);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Coupon_without_a_product_is_created_for_all_products_of_its_owner()
    {
        var coupon = new Coupon(WellKnownUsers.Explorer, null, null, 20, Tomorrow, Now);

        coupon.ProductEntityId.Should().BeNull();
        coupon.OwnerId.Should().Be(WellKnownUsers.Explorer);
    }

    [Theory]
    [InlineData(2026, 5, 10)]
    [InlineData(2026, 5, 9)]
    public void Coupon_that_does_not_expire_after_today_is_rejected(int year, int month, int day)
    {
        var create = () => new Coupon(WellKnownUsers.Explorer, null, null, 20, new DateOnly(year, month, day), Now);

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Coupon_with_a_percent_outside_1_to_100_is_rejected(int percent)
    {
        var create = () => new Coupon(WellKnownUsers.Explorer, null, null, percent, Tomorrow, Now);

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public void Coupon_with_a_percent_on_the_edge_of_the_range_is_created(int percent)
    {
        var coupon = new Coupon(WellKnownUsers.Explorer, null, null, percent, Tomorrow, Now);

        coupon.Percent.Should().Be(percent);
    }

    [Fact]
    public void Coupon_code_has_8_characters()
    {
        var coupon = new Coupon(WellKnownUsers.Explorer, null, null, 20, Tomorrow, Now);

        coupon.Code.Should().HaveLength(8);
    }

    [Fact]
    public void Coupon_bound_to_a_tour_discounts_only_that_tour()
    {
        var boundTour = new Product(Guid.NewGuid(), "Vezana tura", WellKnownUsers.Explorer, 500);
        var pricierTourOfTheOwner = new Product(Guid.NewGuid(), "Skuplja tura", WellKnownUsers.Explorer, 1500);
        var coupon = new Coupon(WellKnownUsers.Explorer, boundTour.EntityId, WellKnownUsers.Explorer, 20, Tomorrow, Now);

        var discount = coupon.DiscountOn([ItemOf(pricierTourOfTheOwner), ItemOf(boundTour)], [pricierTourOfTheOwner, boundTour], []);

        discount.Should().Be(new CouponDiscount(coupon.Code, boundTour.EntityId, boundTour.Name, 100));
    }

    [Fact]
    public void Coupon_not_bound_to_a_tour_discounts_the_most_expensive_tour_of_its_owner()
    {
        var cheaperTourOfTheOwner = new Product(Guid.NewGuid(), "Jeftinija tura", WellKnownUsers.Explorer, 500);
        var pricierTourOfTheOwner = new Product(Guid.NewGuid(), "Skuplja tura", WellKnownUsers.Explorer, 1500);
        var tourOfAnotherAuthor = new Product(Guid.NewGuid(), "Tuđa tura", WellKnownUsers.SecondExplorer, 3000);
        var coupon = new Coupon(WellKnownUsers.Explorer, null, null, 20, Tomorrow, Now);

        var discount = coupon.DiscountOn(
            [ItemOf(cheaperTourOfTheOwner), ItemOf(tourOfAnotherAuthor), ItemOf(pricierTourOfTheOwner)],
            [cheaperTourOfTheOwner, tourOfAnotherAuthor, pricierTourOfTheOwner],
            []);

        discount.Should().Be(new CouponDiscount(coupon.Code, pricierTourOfTheOwner.EntityId, pricierTourOfTheOwner.Name, 300));
    }

    [Fact]
    public void Item_whose_product_no_longer_exists_gets_no_discount()
    {
        var tourWithoutProduct = new Product(Guid.NewGuid(), "Tura bez proizvoda", WellKnownUsers.Explorer, 1500);
        var tourOfTheOwner = new Product(Guid.NewGuid(), "Tura autora", WellKnownUsers.Explorer, 500);
        var coupon = new Coupon(WellKnownUsers.Explorer, null, null, 20, Tomorrow, Now);

        var discount = coupon.DiscountOn([ItemOf(tourWithoutProduct), ItemOf(tourOfTheOwner)], [tourOfTheOwner], []);

        discount.Should().Be(new CouponDiscount(coupon.Code, tourOfTheOwner.EntityId, tourOfTheOwner.Name, 100));
    }

    [Theory]
    [InlineData(1000, 15, 150)]
    [InlineData(999, 15, 149)]
    [InlineData(5, 10, 0)]
    [InlineData(700, 100, 700)]
    public void Discount_is_the_coupon_percent_of_the_price_of_that_one_tour_rounded_down(int price, int percent, int expectedAmount)
    {
        var tour = new Product(Guid.NewGuid(), "Tura", WellKnownUsers.Explorer, price);
        var otherTour = new Product(Guid.NewGuid(), "Druga tura", WellKnownUsers.SecondExplorer, 1000);
        var coupon = new Coupon(WellKnownUsers.Explorer, null, null, percent, Tomorrow, Now);

        var discount = coupon.DiscountOn([ItemOf(tour), ItemOf(otherTour)], [tour, otherTour], []);

        discount.Amount.Should().Be(expectedAmount);
    }

    [Fact]
    public void Coupon_is_still_valid_on_the_day_it_expires()
    {
        var coupon = new Coupon(WellKnownUsers.Explorer, null, null, 20, Tomorrow, Now);

        var ensureValid = () => coupon.EnsureValidOn(Tomorrow);

        ensureValid.Should().NotThrow();
    }

    [Fact]
    public void Coupon_is_not_applied_after_the_day_it_expires()
    {
        var coupon = new Coupon(WellKnownUsers.Explorer, null, null, 20, Tomorrow, Now);

        var ensureValid = () => coupon.EnsureValidOn(Tomorrow.AddDays(1));

        ensureValid.Should().Throw<DomainException>();
    }

    [Fact]
    public void Coupon_bound_to_a_tour_that_is_not_in_the_cart_is_rejected()
    {
        var otherTourOfTheOwner = new Product(Guid.NewGuid(), "Druga tura", WellKnownUsers.Explorer, 500);
        var coupon = new Coupon(WellKnownUsers.Explorer, Guid.NewGuid(), WellKnownUsers.Explorer, 20, Tomorrow, Now);

        var discountOn = () => coupon.DiscountOn([ItemOf(otherTourOfTheOwner)], [otherTourOfTheOwner], ["Vezana tura"]);

        discountOn.Should().Throw<DomainException>();
    }

    [Fact]
    public void Coupon_not_bound_to_a_tour_is_rejected_when_the_cart_has_no_tour_of_its_owner()
    {
        var tourOfAnotherAuthor = new Product(Guid.NewGuid(), "Tuđa tura", WellKnownUsers.SecondExplorer, 500);
        var coupon = new Coupon(WellKnownUsers.Explorer, null, null, 20, Tomorrow, Now);

        var discountOn = () => coupon.DiscountOn([ItemOf(tourOfAnotherAuthor)], [tourOfAnotherAuthor], ["Tura autora"]);

        discountOn.Should().Throw<DomainException>();
    }

    private static OrderItem ItemOf(Product product)
    {
        return new OrderItem(product.EntityId, product.Name, product.Price);
    }
}
