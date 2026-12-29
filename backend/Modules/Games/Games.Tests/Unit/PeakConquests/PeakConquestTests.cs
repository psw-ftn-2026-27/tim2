using FluentAssertions;
using Games.Domain.Locations;
using Games.Domain.PeakConquests;
using Games.Domain.SocialChallengeContents;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.PeakConquests;

public class PeakConquestTests
{
    private const string ValidName = "Vrhovi Fruške gore";
    private const string ValidDescription = "Zajednički uspon u tri etape.";
    private static readonly DateTime CreatedAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = CreatedAt.AddHours(1);

    private static SocialChallengeContent ContentNamed(string name) =>
        new(name, new TimeOnly(10, 0), TimeSpan.FromHours(2), 4, 150, 30, "Bravo!", new Location(45.1510, 19.7110));

    private static PeakConquest CreateConquestWithThreeChallenges()
    {
        var conquest = new PeakConquest(ValidName, ValidDescription, PeakConquestDifficulty.Medium, CreatedAt);
        conquest.AddChallenge(ContentNamed("Prvi"), CreatedAt);
        conquest.AddChallenge(ContentNamed("Drugi"), CreatedAt);
        conquest.AddChallenge(ContentNamed("Treći"), CreatedAt);
        return conquest;
    }

    // All of its challenges have a location, so only the state can reject an action on it.
    private static PeakConquest CreateConquestIn(PeakConquestStatus status)
    {
        var conquest = CreateConquestWithThreeChallenges();
        if (status == PeakConquestStatus.Draft)
        {
            return conquest;
        }
        conquest.Publish(CreatedAt);
        if (status == PeakConquestStatus.Published)
        {
            return conquest;
        }
        conquest.Retire();
        if (status == PeakConquestStatus.Retired)
        {
            return conquest;
        }
        conquest.Archive();
        return conquest;
    }

    private static void ShouldHoldInOrder(PeakConquest conquest, params PeakChallenge[] expected)
    {
        conquest.Challenges.Should().Equal(expected);
        conquest.Challenges.Select(challenge => challenge.Number).Should().Equal(Enumerable.Range(1, expected.Length));
    }

    [Fact]
    public void New_conquest_is_a_draft_without_challenges()
    {
        var conquest = new PeakConquest(ValidName, ValidDescription, PeakConquestDifficulty.Easy, CreatedAt);

        conquest.Status.Should().Be(PeakConquestStatus.Draft);
        conquest.Challenges.Should().BeEmpty();
    }

    [Theory]
    [InlineData(2)]
    [InlineData(61)]
    public void Conquest_rejects_a_name_outside_the_allowed_length(int length)
    {
        var creation = () => new PeakConquest(new string('a', length), ValidDescription, PeakConquestDifficulty.Easy, CreatedAt);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1001)]
    public void Conquest_rejects_a_description_outside_the_allowed_length(int length)
    {
        var creation = () => new PeakConquest(ValidName, new string('a', length), PeakConquestDifficulty.Easy, CreatedAt);

        creation.Should().Throw<DomainException>();
    }

    // 0 is what a request without a difficulty is read as.
    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Conquest_rejects_an_unknown_difficulty(int difficulty)
    {
        var creation = () => new PeakConquest(ValidName, ValidDescription, (PeakConquestDifficulty)difficulty, CreatedAt);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void New_challenge_goes_to_the_end()
    {
        var conquest = CreateConquestWithThreeChallenges();

        conquest.AddChallenge(ContentNamed("Četvrti"), Later);

        conquest.Challenges.Select(challenge => challenge.Content.Name).Should().Equal("Prvi", "Drugi", "Treći", "Četvrti");
        conquest.Challenges.Select(challenge => challenge.Number).Should().Equal(1, 2, 3, 4);
    }

    [Fact]
    public void Challenge_moved_up_changes_places_only_with_the_one_before_it()
    {
        var conquest = CreateConquestWithThreeChallenges();
        var before = conquest.Challenges;

        conquest.MoveChallengeUp(before[2].Id, Later);

        ShouldHoldInOrder(conquest, before[0], before[2], before[1]);
    }

    [Fact]
    public void Challenge_moved_down_changes_places_only_with_the_one_after_it()
    {
        var conquest = CreateConquestWithThreeChallenges();
        var before = conquest.Challenges;

        conquest.MoveChallengeDown(before[0].Id, Later);

        ShouldHoldInOrder(conquest, before[1], before[0], before[2]);
    }

    [Fact]
    public void First_challenge_cannot_be_moved_up_and_the_order_stays_the_same()
    {
        var conquest = CreateConquestWithThreeChallenges();
        var before = conquest.Challenges;

        var moving = () => conquest.MoveChallengeUp(before[0].Id, Later);

        moving.Should().Throw<DomainException>();
        ShouldHoldInOrder(conquest, [.. before]);
    }

    [Fact]
    public void Last_challenge_cannot_be_moved_down_and_the_order_stays_the_same()
    {
        var conquest = CreateConquestWithThreeChallenges();
        var before = conquest.Challenges;

        var moving = () => conquest.MoveChallengeDown(before[2].Id, Later);

        moving.Should().Throw<DomainException>();
        ShouldHoldInOrder(conquest, [.. before]);
    }

    [Fact]
    public void Removing_a_challenge_from_the_middle_leaves_no_gap_in_the_numbers()
    {
        var conquest = CreateConquestWithThreeChallenges();
        var before = conquest.Challenges;

        conquest.RemoveChallenge(before[1].Id, Later);

        ShouldHoldInOrder(conquest, before[0], before[2]);
    }

    [Fact]
    public void Changed_challenge_keeps_its_identity_and_its_place()
    {
        var conquest = CreateConquestWithThreeChallenges();
        var before = conquest.Challenges;
        var content = ContentNamed("Izmenjeni drugi");

        conquest.UpdateChallenge(before[1].Id, content, Later);

        ShouldHoldInOrder(conquest, [.. before]);
        conquest.Challenges[1].Content.Should().Be(content);
    }

    public static TheoryData<Action<PeakConquest>> ActionsOnUnknownChallenge => new()
    {
        conquest => conquest.UpdateChallenge(Guid.NewGuid(), ContentNamed("Nepoznati"), Later),
        conquest => conquest.MoveChallengeUp(Guid.NewGuid(), Later),
        conquest => conquest.MoveChallengeDown(Guid.NewGuid(), Later),
        conquest => conquest.RemoveChallenge(Guid.NewGuid(), Later)
    };

    [Theory]
    [MemberData(nameof(ActionsOnUnknownChallenge))]
    public void Action_on_a_challenge_outside_the_conquest_is_rejected_and_the_challenges_stay_the_same(Action<PeakConquest> action)
    {
        var conquest = CreateConquestWithThreeChallenges();
        var before = conquest.Challenges;
        var contentsBefore = before.Select(challenge => challenge.Content).ToList();

        var attempt = () => action(conquest);

        attempt.Should().Throw<NotFoundException>();
        ShouldHoldInOrder(conquest, [.. before]);
        conquest.Challenges.Select(challenge => challenge.Content).Should().Equal(contentsBefore);
        conquest.LastChangedAt.Should().Be(CreatedAt);
    }

    public static TheoryData<Action<PeakConquest>> SuccessfulChanges => new()
    {
        conquest => conquest.Update("Novi naziv", ValidDescription, PeakConquestDifficulty.Hard, Later),
        conquest => conquest.AddChallenge(ContentNamed("Četvrti"), Later),
        conquest => conquest.UpdateChallenge(conquest.Challenges[1].Id, ContentNamed("Izmenjeni"), Later),
        conquest => conquest.MoveChallengeUp(conquest.Challenges[1].Id, Later),
        conquest => conquest.MoveChallengeDown(conquest.Challenges[1].Id, Later),
        conquest => conquest.RemoveChallenge(conquest.Challenges[1].Id, Later)
    };

    [Theory]
    [MemberData(nameof(SuccessfulChanges))]
    public void Every_successful_change_sets_the_time_of_the_last_change(Action<PeakConquest> change)
    {
        var conquest = CreateConquestWithThreeChallenges();

        change(conquest);

        conquest.LastChangedAt.Should().Be(Later);
    }

    public static TheoryData<Action<PeakConquest>> RejectedChanges => new()
    {
        conquest => conquest.Update("ab", ValidDescription, PeakConquestDifficulty.Hard, Later),
        conquest => conquest.MoveChallengeUp(conquest.Challenges[0].Id, Later),
        conquest => conquest.MoveChallengeDown(conquest.Challenges[2].Id, Later)
    };

    [Theory]
    [MemberData(nameof(RejectedChanges))]
    public void Rejected_change_leaves_the_time_of_the_last_change(Action<PeakConquest> change)
    {
        var conquest = CreateConquestWithThreeChallenges();

        var attempt = () => change(conquest);

        attempt.Should().Throw<DomainException>();
        conquest.LastChangedAt.Should().Be(CreatedAt);
    }

    [Fact]
    public void Draft_with_three_challenges_that_all_have_a_location_is_published()
    {
        var conquest = CreateConquestIn(PeakConquestStatus.Draft);

        conquest.Publish(CreatedAt);

        conquest.Status.Should().Be(PeakConquestStatus.Published);
    }

    [Fact]
    public void Draft_with_two_challenges_cannot_be_published_and_stays_a_draft()
    {
        var conquest = new PeakConquest(ValidName, ValidDescription, PeakConquestDifficulty.Medium, CreatedAt);
        conquest.AddChallenge(ContentNamed("Prvi"), CreatedAt);
        conquest.AddChallenge(ContentNamed("Drugi"), CreatedAt);

        var publishing = () => conquest.Publish(CreatedAt);

        publishing.Should().Throw<DomainException>();
        conquest.Status.Should().Be(PeakConquestStatus.Draft);
    }

    [Fact]
    public void Draft_with_a_challenge_without_a_location_cannot_be_published_and_stays_a_draft()
    {
        var conquest = new PeakConquest(ValidName, ValidDescription, PeakConquestDifficulty.Medium, CreatedAt);
        conquest.AddChallenge(ContentNamed("Prvi"), CreatedAt);
        conquest.AddChallenge(new SocialChallengeContent("Drugi", new TimeOnly(10, 0), TimeSpan.FromHours(2), 4, 150, 30, "Bravo!", null), CreatedAt);
        conquest.AddChallenge(ContentNamed("Treći"), CreatedAt);

        var publishing = () => conquest.Publish(CreatedAt);

        publishing.Should().Throw<DomainException>();
        conquest.Status.Should().Be(PeakConquestStatus.Draft);
    }

    [Fact]
    public void Complete_draft_changed_since_the_administrator_saw_it_cannot_be_published_and_stays_a_draft()
    {
        var conquest = CreateConquestIn(PeakConquestStatus.Draft);
        conquest.Update("Novi naziv", ValidDescription, PeakConquestDifficulty.Hard, Later);

        var publishing = () => conquest.Publish(CreatedAt);

        publishing.Should().Throw<DomainException>();
        conquest.Status.Should().Be(PeakConquestStatus.Draft);
    }

    [Theory]
    [InlineData(PeakConquestStatus.Published)]
    [InlineData(PeakConquestStatus.Retired)]
    [InlineData(PeakConquestStatus.Archived)]
    public void Conquest_that_is_not_a_draft_cannot_be_published_and_keeps_its_state(PeakConquestStatus status)
    {
        var conquest = CreateConquestIn(status);

        var publishing = () => conquest.Publish(CreatedAt);

        publishing.Should().Throw<DomainException>();
        conquest.Status.Should().Be(status);
    }

    [Fact]
    public void Published_conquest_is_retired()
    {
        var conquest = CreateConquestIn(PeakConquestStatus.Published);

        conquest.Retire();

        conquest.Status.Should().Be(PeakConquestStatus.Retired);
    }

    [Theory]
    [InlineData(PeakConquestStatus.Draft)]
    [InlineData(PeakConquestStatus.Retired)]
    [InlineData(PeakConquestStatus.Archived)]
    public void Conquest_that_is_not_published_cannot_be_retired_and_keeps_its_state(PeakConquestStatus status)
    {
        var conquest = CreateConquestIn(status);

        var retiring = () => conquest.Retire();

        retiring.Should().Throw<DomainException>();
        conquest.Status.Should().Be(status);
    }

    [Fact]
    public void Retired_conquest_is_archived()
    {
        var conquest = CreateConquestIn(PeakConquestStatus.Retired);

        conquest.Archive();

        conquest.Status.Should().Be(PeakConquestStatus.Archived);
    }

    [Theory]
    [InlineData(PeakConquestStatus.Draft)]
    [InlineData(PeakConquestStatus.Published)]
    [InlineData(PeakConquestStatus.Archived)]
    public void Conquest_that_is_not_retired_cannot_be_archived_and_keeps_its_state(PeakConquestStatus status)
    {
        var conquest = CreateConquestIn(status);

        var archiving = () => conquest.Archive();

        archiving.Should().Throw<DomainException>();
        conquest.Status.Should().Be(status);
    }

    // Every change that succeeds on a draft, in every other state.
    public static TheoryData<PeakConquestStatus, Action<PeakConquest>> ChangesOutsideDraft
    {
        get
        {
            var data = new TheoryData<PeakConquestStatus, Action<PeakConquest>>();
            foreach (Action<PeakConquest> change in SuccessfulChanges)
            {
                data.Add(PeakConquestStatus.Published, change);
                data.Add(PeakConquestStatus.Retired, change);
                data.Add(PeakConquestStatus.Archived, change);
            }
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(ChangesOutsideDraft))]
    public void Conquest_that_is_not_a_draft_rejects_every_change_and_stays_the_same(PeakConquestStatus status, Action<PeakConquest> change)
    {
        var conquest = CreateConquestIn(status);
        var before = conquest.Challenges;
        var contentsBefore = before.Select(challenge => challenge.Content).ToList();

        var attempt = () => change(conquest);

        attempt.Should().Throw<DomainException>();
        conquest.Name.Should().Be(ValidName);
        ShouldHoldInOrder(conquest, [.. before]);
        conquest.Challenges.Select(challenge => challenge.Content).Should().Equal(contentsBefore);
        conquest.LastChangedAt.Should().Be(CreatedAt);
    }

    [Theory]
    [InlineData(PeakConquestStatus.Published)]
    [InlineData(PeakConquestStatus.Retired)]
    public void Published_or_retired_conquest_cannot_be_deleted(PeakConquestStatus status)
    {
        var conquest = CreateConquestIn(status);

        var deletion = () => conquest.EnsureCanBeDeleted();

        deletion.Should().Throw<DomainException>();
    }

    [Fact]
    public void Archived_conquest_can_be_deleted()
    {
        var conquest = CreateConquestIn(PeakConquestStatus.Archived);

        var deletion = () => conquest.EnsureCanBeDeleted();

        deletion.Should().NotThrow();
    }

    [Theory]
    [InlineData(PeakConquestDifficulty.Easy, 0, 0)]
    [InlineData(PeakConquestDifficulty.Medium, 3, 0)]
    [InlineData(PeakConquestDifficulty.Hard, 0, 5)]
    public void Club_with_enough_badges_for_the_difficulty_lacks_none(PeakConquestDifficulty difficulty, int easyBadges, int mediumBadges)
    {
        var conquest = new PeakConquest(ValidName, ValidDescription, difficulty, CreatedAt);

        var missing = conquest.MissingBadges(new ClubBadges(easyBadges, mediumBadges));

        missing.Should().BeNull();
    }

    // The club has plenty of badges of the difficulty that does not count.
    [Theory]
    [InlineData(PeakConquestDifficulty.Medium, 2, 9, PeakConquestDifficulty.Easy)]
    [InlineData(PeakConquestDifficulty.Hard, 9, 4, PeakConquestDifficulty.Medium)]
    public void Club_one_badge_short_lacks_one_from_the_difficulty_below(
        PeakConquestDifficulty difficulty, int easyBadges, int mediumBadges, PeakConquestDifficulty missingFrom)
    {
        var conquest = new PeakConquest(ValidName, ValidDescription, difficulty, CreatedAt);

        var missing = conquest.MissingBadges(new ClubBadges(easyBadges, mediumBadges));

        missing.Should().Be(new BadgeShortage(1, missingFrom));
    }
}
