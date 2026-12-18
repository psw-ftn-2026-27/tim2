using FluentAssertions;
using Games.Domain.HiddenPoints;
using Games.Domain.Locations;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHunts;

public class HuntLocationChallengeTests
{
    private static HiddenPointLayout CreateLayout()
    {
        var start = new Location(45.2551, 19.8451);
        return new HiddenPointLayout(start, [new HiddenPoint("/uploads/tacka-1.jpg", new Location(start.Latitude + 0.0009, start.Longitude))]);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("123456789012345678901234567890123456789012345678901234567890")]
    public void Treasure_hunt_location_challenge_with_a_name_of_three_or_sixty_characters_is_created(string name)
    {
        var layout = CreateLayout();

        var challenge = new HuntLocationChallenge(name, layout);

        challenge.Name.Should().Be(name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("  ab  ")]
    [InlineData("1234567890123456789012345678901234567890123456789012345678901")]
    public void Treasure_hunt_location_challenge_with_a_name_outside_the_allowed_length_cannot_be_created(string name)
    {
        var layout = CreateLayout();

        var creation = () => new HuntLocationChallenge(name, layout);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Treasure_hunt_location_challenge_without_a_start_location_and_hidden_points_cannot_be_created()
    {
        var creation = () => new HuntLocationChallenge("Petrovaradinska tvrđava", null!);

        creation.Should().Throw<DomainException>();
    }
}
