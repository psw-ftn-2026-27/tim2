using Games.Domain.Locations;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHunts;

public sealed class TreasureHunt : AggregateRoot
{
    private const int MinimumNameLength = 3;
    private const int MaximumNameLength = 60;
    private const int MaximumDescriptionLength = 1000;
    private const int MinimumXp = 1;
    private const int MaximumXp = 1000;
    // Together with the quiz, a treasure hunt then has at least three challenges.
    private const int MinimumLocationChallengeCount = 2;

    private readonly List<HuntLocationChallenge> _locationChallenges = [];

    public string Name { get; private set; }
    public string Description { get; private set; }
    public int Xp { get; private set; }
    public TreasureHuntStatus Status { get; private set; }
    // Challenge number 1.
    public HuntQuiz Quiz { get; private set; }
    // Challenges number 2 to N, numbered by their position in this list.
    public IReadOnlyList<HuntLocationChallenge> LocationChallenges => _locationChallenges;
    public Location StartLocation => Quiz.Location.Location;

    private TreasureHunt()
    {
        Name = null!;
        Description = null!;
        Quiz = null!;
    }

    public TreasureHunt(string name, string description, int xp, HuntQuiz quiz, List<HuntLocationChallenge> locationChallenges)
        : base(Guid.NewGuid())
    {
        Validate(name, description, xp, quiz, locationChallenges);

        Name = name.Trim();
        Description = description.Trim();
        Xp = xp;
        Quiz = quiz;
        _locationChallenges.AddRange(locationChallenges);
        Status = TreasureHuntStatus.Draft;
    }

    public void Update(string name, string description, int xp, HuntQuiz quiz, List<HuntLocationChallenge> locationChallenges)
    {
        if (Status != TreasureHuntStatus.Draft)
        {
            throw new DomainException("Only a draft treasure hunt can be changed.");
        }

        Validate(name, description, xp, quiz, locationChallenges);

        Name = name.Trim();
        Description = description.Trim();
        Xp = xp;
        Quiz = quiz;
        _locationChallenges.Clear();
        _locationChallenges.AddRange(locationChallenges);
    }

    public void EnsureCanBeDeleted()
    {
        EnsureStatusIsOneOf(TreasureHuntStatus.Draft, TreasureHuntStatus.Archived);
    }

    public void Publish()
    {
        EnsureStatusIsOneOf(TreasureHuntStatus.Draft);

        Status = TreasureHuntStatus.Published;
    }

    public void Retire()
    {
        EnsureStatusIsOneOf(TreasureHuntStatus.Published);

        Status = TreasureHuntStatus.Retired;
    }

    public void Archive()
    {
        EnsureStatusIsOneOf(TreasureHuntStatus.Retired);

        Status = TreasureHuntStatus.Archived;
    }

    // A draft is not visible to players yet, so its leaderboard is not available either.
    public bool IsLeaderboardAvailable()
    {
        return Status != TreasureHuntStatus.Draft;
    }

    // The treasure hunt starts with its quiz, so the player must stand inside the quiz range.
    public void EnsureCanBeStartedFrom(Location position)
    {
        if (Status != TreasureHuntStatus.Published)
        {
            throw new DomainException("Only a published treasure hunt can be started.");
        }
        if (StartLocation.DistanceInMetersTo(position) > Quiz.Location.RangeInMeters)
        {
            throw new DomainException("You are outside the range of the treasure hunt quiz. Come closer to start it.");
        }
    }

    private void EnsureStatusIsOneOf(params TreasureHuntStatus[] allowedStatuses)
    {
        if (!allowedStatuses.Contains(Status))
        {
            throw new DomainException($"This action is not allowed for a treasure hunt in the {Status} state.");
        }
    }

    private static void Validate(string name, string description, int xp, HuntQuiz quiz, List<HuntLocationChallenge> locationChallenges)
    {
        ValidateName(name);
        ValidateDescription(description);
        ValidateXp(xp);
        ValidateChallenges(quiz, locationChallenges);
    }

    private static void ValidateName(string name)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length < MinimumNameLength || trimmedName.Length > MaximumNameLength)
        {
            throw new DomainException($"A treasure hunt name must have from {MinimumNameLength} to {MaximumNameLength} characters.");
        }
    }

    private static void ValidateDescription(string description)
    {
        var trimmedDescription = description?.Trim() ?? string.Empty;
        if (trimmedDescription.Length == 0)
        {
            throw new DomainException("A treasure hunt requires a description.");
        }
        if (trimmedDescription.Length > MaximumDescriptionLength)
        {
            throw new DomainException($"A treasure hunt description can have at most {MaximumDescriptionLength} characters.");
        }
    }

    private static void ValidateXp(int xp)
    {
        if (xp < MinimumXp || xp > MaximumXp)
        {
            throw new DomainException($"A treasure hunt must carry from {MinimumXp} to {MaximumXp} XP.");
        }
    }

    private static void ValidateChallenges(HuntQuiz quiz, List<HuntLocationChallenge> locationChallenges)
    {
        if (quiz is null)
        {
            throw new DomainException("A treasure hunt requires a quiz as its first challenge.");
        }
        if ((locationChallenges?.Count ?? 0) < MinimumLocationChallengeCount)
        {
            throw new DomainException($"A treasure hunt requires at least {MinimumLocationChallengeCount} location challenges after its quiz.");
        }
    }
}
