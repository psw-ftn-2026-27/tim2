using Games.Domain.Locations;
using Games.Domain.SocialChallengeContents;
using Games.Domain.TimeWindows;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.SocialChallenges;

public sealed class SocialChallenge : AggregateRoot
{
    private const int MinimumRequiredParticipantsForTraitor = 4;

    public string Name { get; private set; }
    public TimeWindow Window { get; private set; }
    public int RequiredParticipants { get; private set; }
    public bool OffersTraitor { get; private set; }
    public int RangeInMeters { get; private set; }
    public int Xp { get; private set; }
    public string CompletionMessage { get; private set; }
    public SocialChallengeStatus Status { get; private set; }
    public Location? Location { get; private set; }

    private SocialChallenge()
    {
        Name = null!;
        Window = null!;
        CompletionMessage = null!;
    }

    public SocialChallenge(
        string name,
        TimeOnly start,
        TimeSpan duration,
        int requiredParticipants,
        bool offersTraitor,
        int rangeInMeters,
        int xp,
        string completionMessage,
        Location? location)
        : base(Guid.NewGuid())
    {
        var content = new SocialChallengeContent(name, start, duration, requiredParticipants, rangeInMeters, xp, completionMessage, location);
        EnsureCanOfferTraitor(offersTraitor, requiredParticipants);

        Name = content.Name;
        Window = content.Window;
        RequiredParticipants = content.RequiredParticipants;
        OffersTraitor = offersTraitor;
        RangeInMeters = content.RangeInMeters;
        Xp = content.Xp;
        CompletionMessage = content.CompletionMessage;
        Location = content.Location;
        Status = SocialChallengeStatus.Draft;
    }

    public void Update(
        string name,
        TimeOnly start,
        TimeSpan duration,
        int requiredParticipants,
        bool offersTraitor,
        int rangeInMeters,
        int xp,
        string completionMessage,
        Location? location)
    {
        if (Status != SocialChallengeStatus.Draft)
        {
            throw new DomainException("Only a draft social challenge can be changed.");
        }

        var content = new SocialChallengeContent(name, start, duration, requiredParticipants, rangeInMeters, xp, completionMessage, location);
        EnsureCanOfferTraitor(offersTraitor, requiredParticipants);

        Name = content.Name;
        Window = content.Window;
        RequiredParticipants = content.RequiredParticipants;
        OffersTraitor = offersTraitor;
        RangeInMeters = content.RangeInMeters;
        Xp = content.Xp;
        CompletionMessage = content.CompletionMessage;
        Location = content.Location;
    }

    public bool IsWithinRange(Location position)
    {
        return Location is not null
            && Location.DistanceInMetersTo(position) <= RangeInMeters;
    }

    public bool IsOpenAt(DateTime utcNow)
    {
        return Window.Contains(utcNow);
    }

    public void EnsureCanBeDeleted()
    {
        if (Status != SocialChallengeStatus.Draft && Status != SocialChallengeStatus.Archived)
        {
            throw new DomainException("Only a draft or archived social challenge can be deleted.");
        }
    }

    public void Publish()
    {
        EnsureStatusIsOneOf(SocialChallengeStatus.Draft);
        if (Location is null)
        {
            throw new DomainException("A social challenge needs a location before it can be published.");
        }

        Status = SocialChallengeStatus.Published;
    }

    public void Retire()
    {
        EnsureStatusIsOneOf(SocialChallengeStatus.Published);

        Status = SocialChallengeStatus.Retired;
    }

    public void Archive()
    {
        EnsureStatusIsOneOf(SocialChallengeStatus.Retired);

        Status = SocialChallengeStatus.Archived;
    }

    public void Repeat()
    {
        EnsureStatusIsOneOf(SocialChallengeStatus.Retired, SocialChallengeStatus.Archived);

        Status = SocialChallengeStatus.Draft;
    }

    private void EnsureStatusIsOneOf(params SocialChallengeStatus[] allowedStatuses)
    {
        if (!allowedStatuses.Contains(Status))
        {
            throw new DomainException($"This action is not allowed for a social challenge in the {Status} state.");
        }
    }

    private static void EnsureCanOfferTraitor(bool offersTraitor, int requiredParticipants)
    {
        if (offersTraitor && requiredParticipants < MinimumRequiredParticipantsForTraitor)
        {
            throw new DomainException($"A social challenge that offers a Traitor game requires at least {MinimumRequiredParticipantsForTraitor} participants.");
        }
    }
}
