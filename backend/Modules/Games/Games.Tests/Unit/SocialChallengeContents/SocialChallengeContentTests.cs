using FluentAssertions;
using Games.Domain.Locations;
using Games.Domain.SocialChallengeContents;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.SocialChallengeContents;

public class SocialChallengeContentTests
{
    private const string ValidName = "Jutarnje trčanje";
    private const int ValidRequiredParticipants = 5;
    private const int ValidRangeInMeters = 200;
    private const int ValidXp = 50;
    private const string ValidCompletionMessage = "Bravo!";
    private static readonly TimeOnly ValidStart = new(7, 0);
    private static readonly TimeSpan ValidDuration = TimeSpan.FromHours(1);
    private static readonly Location ValidLocation = new(45.2551, 19.8451);

    [Theory]
    [InlineData("ab")]
    [InlineData("  ab  ")]
    [InlineData("   \t\n  ")]
    [InlineData("1234567890123456789012345678901234567890123456789012345678901")]
    public void Content_rejects_a_name_outside_the_allowed_length(string name)
    {
        var creation = () => new SocialChallengeContent(name, ValidStart, ValidDuration, ValidRequiredParticipants, ValidRangeInMeters, ValidXp, ValidCompletionMessage, ValidLocation);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Content_rejects_an_invalid_time_window()
    {
        var creation = () => new SocialChallengeContent(ValidName, ValidStart, TimeSpan.FromMinutes(14), ValidRequiredParticipants, ValidRangeInMeters, ValidXp, ValidCompletionMessage, ValidLocation);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(101)]
    public void Content_rejects_a_number_of_participants_outside_the_allowed_range(int requiredParticipants)
    {
        var creation = () => new SocialChallengeContent(ValidName, ValidStart, ValidDuration, requiredParticipants, ValidRangeInMeters, ValidXp, ValidCompletionMessage, ValidLocation);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(9)]
    [InlineData(1001)]
    public void Content_rejects_a_range_outside_the_allowed_meters(int rangeInMeters)
    {
        var creation = () => new SocialChallengeContent(ValidName, ValidStart, ValidDuration, ValidRequiredParticipants, rangeInMeters, ValidXp, ValidCompletionMessage, ValidLocation);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1001)]
    public void Content_rejects_xp_outside_the_allowed_range(int xp)
    {
        var creation = () => new SocialChallengeContent(ValidName, ValidStart, ValidDuration, ValidRequiredParticipants, ValidRangeInMeters, xp, ValidCompletionMessage, ValidLocation);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \t\n ")]
    public void Content_rejects_an_empty_completion_message(string completionMessage)
    {
        var creation = () => new SocialChallengeContent(ValidName, ValidStart, ValidDuration, ValidRequiredParticipants, ValidRangeInMeters, ValidXp, completionMessage, ValidLocation);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Content_rejects_a_completion_message_longer_than_two_hundred_characters()
    {
        var completionMessage = new string('a', 201);

        var creation = () => new SocialChallengeContent(ValidName, ValidStart, ValidDuration, ValidRequiredParticipants, ValidRangeInMeters, ValidXp, completionMessage, ValidLocation);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Content_accepts_all_lower_bounds()
    {
        var creation = () => new SocialChallengeContent("abc", ValidStart, ValidDuration, 2, 10, 1, "a", ValidLocation);

        creation.Should().NotThrow();
    }

    [Fact]
    public void Content_accepts_all_upper_bounds()
    {
        var creation = () => new SocialChallengeContent(new string('a', 60), ValidStart, ValidDuration, 100, 1000, 1000, new string('a', 200), ValidLocation);

        creation.Should().NotThrow();
    }

    [Fact]
    public void Content_keeps_its_name_and_completion_message_without_surrounding_whitespace()
    {
        var content = new SocialChallengeContent("  \tJutarnje trčanje\n ", ValidStart, ValidDuration, ValidRequiredParticipants, ValidRangeInMeters, ValidXp, " \nBravo!\t ", ValidLocation);

        content.Name.Should().Be("Jutarnje trčanje");
        content.CompletionMessage.Should().Be("Bravo!");
    }
}
