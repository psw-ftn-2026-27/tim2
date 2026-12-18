using Exploration.Domain.Locations;
using Exploration.Domain.SurveyAnswers;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.SurveyAnswers;

public class AnswerChoicesTests
{
    private static Location CreateLocation()
    {
        return new Location(45.2517, 19.8659);
    }

    [Fact]
    public void Choices_without_a_difficulty_are_rejected()
    {
        var creation = () => new AnswerChoices([], ["tvrđava"], CreateLocation(), null);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Choices_without_a_tag_are_rejected()
    {
        var creation = () => new AnswerChoices([TourDifficulty.Easy], [], CreateLocation(), null);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("tvrđava", "tvrđava")]
    [InlineData("Tvrđava", "tvrđava")]
    public void Choices_with_a_repeated_tag_are_rejected(string firstTag, string secondTag)
    {
        var creation = () => new AnswerChoices([TourDifficulty.Easy], [firstTag, secondTag], CreateLocation(), null);

        creation.Should().Throw<DomainException>();
    }
}
