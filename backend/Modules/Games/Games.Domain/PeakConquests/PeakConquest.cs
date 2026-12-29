using Games.Domain.SocialChallengeContents;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.PeakConquests;

public sealed class PeakConquest : AggregateRoot
{
    private const int MinimumNameLength = 3;
    private const int MaximumNameLength = 60;
    private const int MaximumDescriptionLength = 1000;

    private readonly List<PeakChallenge> _challenges = [];

    public string Name { get; private set; }
    public string Description { get; private set; }
    public PeakConquestDifficulty Difficulty { get; private set; }
    public PeakConquestStatus Status { get; private set; }
    public DateTime LastChangedAt { get; private set; }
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
