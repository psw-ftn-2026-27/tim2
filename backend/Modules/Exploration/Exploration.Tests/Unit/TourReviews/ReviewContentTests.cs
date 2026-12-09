using Exploration.Domain.TourReviews;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.TourReviews;

public class ReviewContentTests
{
    [Theory]
    [InlineData(0, "Lepa tura.")]
    [InlineData(6, "Lepa tura.")]
    [InlineData(4, "")]
    [InlineData(4, "   ")]
    public void Review_content_with_a_rating_outside_one_to_five_or_an_empty_comment_is_not_created(int rating, string comment)
    {
        var creating = () => new ReviewContent(rating, comment, []);

        creating.Should().Throw<DomainException>();
    }
}
