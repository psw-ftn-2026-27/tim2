using Games.Domain.SocialChallengeContents;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.PeakConquests;

public sealed class PeakConquest : AggregateRoot
{
    private const int MinimumNameLength = 3;
    private const int MaximumNameLength = 60;
    private const int MaximumDescriptionLength = 1000;
    private const int MinimumChallengesToPublish = 3;
    private const int EasyBadgesForMedium = 3;
    private const int MediumBadgesForHard = 5;

    private readonly List<PeakChallenge> _challenges = [];

    public string Name { get; private set; }
    public string Description { get; private set; }
    public PeakConquestDifficulty Difficulty { get; private set; }
    public PeakConquestStatus Status { get; private set; }
    public DateTime LastChangedAt { get; private set; }
    // When a club last solved a challenge of this conquest. A solution is stored with the club's registration, so without
    // this the conquest's row would stay the same, and its concurrency token would miss both an archiving and a solution
    // of another club made at the same moment. It is not LastChangedAt, because that one means a change by the administrator.
    public DateTime? LastSolvedAt { get; private set; }
    // Sorted here, because the database returns the rows of the challenges in any order.
    public IReadOnlyList<PeakChallenge> Challenges => _challenges.OrderBy(challenge => challenge.Number).ToList();

    private PeakConquest()
    {
        Name = null!;
        Description = null!;
    }

    public PeakConquest(string name, string description, PeakConquestDifficulty difficulty, DateTime now)
        : base(Guid.NewGuid())
    {
        Validate(name, description, difficulty);

        Name = name.Trim();
        Description = description.Trim();
        Difficulty = difficulty;
        Status = PeakConquestStatus.Draft;
        LastChangedAt = now;
    }

    public void Update(string name, string description, PeakConquestDifficulty difficulty, DateTime now)
    {
        EnsureIsDraft();
        Validate(name, description, difficulty);

        Name = name.Trim();
        Description = description.Trim();
        Difficulty = difficulty;
        LastChangedAt = now;
    }

    public void AddChallenge(SocialChallengeContent content, DateTime now)
    {
        EnsureIsDraft();

        var challenge = new PeakChallenge(content);
        List<PeakChallenge> ordered = [.. Challenges, challenge];
        _challenges.Add(challenge);
        Renumber(ordered);
        LastChangedAt = now;
    }

    public void UpdateChallenge(Guid challengeId, SocialChallengeContent content, DateTime now)
    {
        EnsureIsDraft();

        GetChallenge(challengeId).ChangeContent(content);
        LastChangedAt = now;
    }

    public void MoveChallengeUp(Guid challengeId, DateTime now)
    {
        EnsureIsDraft();
        var ordered = Challenges.ToList();
        var index = ordered.IndexOf(GetChallenge(challengeId));
        if (index == 0)
        {
            throw new DomainException("The first challenge cannot be moved up.");
        }

        (ordered[index - 1], ordered[index]) = (ordered[index], ordered[index - 1]);
        Renumber(ordered);
        LastChangedAt = now;
    }

    public void MoveChallengeDown(Guid challengeId, DateTime now)
    {
        EnsureIsDraft();
        var ordered = Challenges.ToList();
        var index = ordered.IndexOf(GetChallenge(challengeId));
        if (index == ordered.Count - 1)
        {
            throw new DomainException("The last challenge cannot be moved down.");
        }

        (ordered[index], ordered[index + 1]) = (ordered[index + 1], ordered[index]);
        Renumber(ordered);
        LastChangedAt = now;
    }

    public void RemoveChallenge(Guid challengeId, DateTime now)
    {
        EnsureIsDraft();

        _challenges.Remove(GetChallenge(challengeId));
        Renumber(Challenges);
        LastChangedAt = now;
    }

    public void EnsureCanBeDeleted()
    {
        if (Status != PeakConquestStatus.Draft && Status != PeakConquestStatus.Archived)
        {
            throw new DomainException("Only a draft or archived peak conquest can be deleted.");
        }
    }

    // lastSeenChangeAt is the LastChangedAt the administrator saw. If it differs, the conquest was changed since then,
    // and the administrator would publish content they have not seen.
    public void Publish(DateTime lastSeenChangeAt)
    {
        EnsureStatusIs(PeakConquestStatus.Draft);
        if (lastSeenChangeAt != LastChangedAt)
        {
            throw new DomainException("The peak conquest was changed since you loaded it. Check the new data and publish it again.");
        }

        var problems = new List<string>();
        if (_challenges.Count < MinimumChallengesToPublish)
        {
            problems.Add($"It needs at least {MinimumChallengesToPublish} challenges.");
        }
        var numbersWithoutLocation = Challenges
            .Where(challenge => challenge.Content.Location is null)
            .Select(challenge => challenge.Number)
            .ToList();
        if (numbersWithoutLocation.Count > 0)
        {
            problems.Add($"Challenges without a location: {string.Join(", ", numbersWithoutLocation)}.");
        }
        if (problems.Count > 0)
        {
            throw new DomainException($"The peak conquest cannot be published. {string.Join(" ", problems)}");
        }

        Status = PeakConquestStatus.Published;
    }

    public void Retire()
    {
        EnsureStatusIs(PeakConquestStatus.Published);

        Status = PeakConquestStatus.Retired;
    }

    public void Archive()
    {
        EnsureStatusIs(PeakConquestStatus.Retired);

        Status = PeakConquestStatus.Archived;
    }

    internal void RecordSolution(DateTime now)
    {
        LastSolvedAt = now;
    }

    // The fewest participants with whom a club can solve every challenge. A published conquest always has challenges.
    public int MinimumTeamSize()
    {
        return _challenges.Max(challenge => challenge.Content.RequiredParticipants);
    }

    // What the club still lacks for this difficulty, or null when it lacks nothing.
    public BadgeShortage? MissingBadges(ClubBadges badges)
    {
        return Difficulty switch
        {
            PeakConquestDifficulty.Medium when badges.Easy < EasyBadgesForMedium =>
                new BadgeShortage(EasyBadgesForMedium - badges.Easy, PeakConquestDifficulty.Easy),
            PeakConquestDifficulty.Hard when badges.Medium < MediumBadgesForHard =>
                new BadgeShortage(MediumBadgesForHard - badges.Medium, PeakConquestDifficulty.Medium),
            _ => null
        };
    }

    private void EnsureStatusIs(PeakConquestStatus requiredStatus)
    {
        if (Status != requiredStatus)
        {
            throw new DomainException($"This action is not allowed for a peak conquest in the {Status} state.");
        }
    }

    private void EnsureIsDraft()
    {
        if (Status != PeakConquestStatus.Draft)
        {
            throw new DomainException("Only a draft peak conquest can be changed.");
        }
    }

    private PeakChallenge GetChallenge(Guid challengeId)
    {
        var challenge = _challenges.FirstOrDefault(candidate => candidate.Id == challengeId);
        if (challenge is null)
        {
            throw new NotFoundException($"Challenge {challengeId} does not exist in this peak conquest.");
        }
        return challenge;
    }

    // Gives the challenges the numbers from 1 in the given order, without gaps.
    private static void Renumber(IReadOnlyList<PeakChallenge> ordered)
    {
        for (var index = 0; index < ordered.Count; index++)
        {
            ordered[index].AssignNumber(index + 1);
        }
    }

    private static void Validate(string name, string description, PeakConquestDifficulty difficulty)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length < MinimumNameLength || trimmedName.Length > MaximumNameLength)
        {
            throw new DomainException($"A peak conquest name must have from {MinimumNameLength} to {MaximumNameLength} characters.");
        }
        var trimmedDescription = description?.Trim() ?? string.Empty;
        if (trimmedDescription.Length == 0)
        {
            throw new DomainException("A peak conquest requires a description.");
        }
        if (trimmedDescription.Length > MaximumDescriptionLength)
        {
            throw new DomainException($"A peak conquest description can have at most {MaximumDescriptionLength} characters.");
        }
        if (!Enum.IsDefined(difficulty))
        {
            throw new DomainException("A peak conquest difficulty must be easy, medium or hard.");
        }
    }
}
