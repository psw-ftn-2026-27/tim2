using Shared.Domain;

namespace Games.Domain.PeakConquestRegistrations;

public sealed class PeakChallengeParticipant : Entity
{
    private static readonly TimeSpan MaximumTimeWithoutCheck = TimeSpan.FromSeconds(20);

    public Guid PlayerId { get; private set; }
    public DateTime LastCheckedAt { get; private set; }
    // Written when the attempt is solved. It stays empty for a player who already got the XP of this challenge before.
    public int? EarnedXp { get; private set; }

    private PeakChallengeParticipant() { }

    internal PeakChallengeParticipant(Guid playerId, DateTime joinedAt)
        : base(Guid.NewGuid())
    {
        PlayerId = playerId;
        LastCheckedAt = joinedAt;
    }

    internal bool IsPresent(ClubRoster roster, DateTime now)
    {
        return roster.HasMember(PlayerId) && now - LastCheckedAt <= MaximumTimeWithoutCheck;
    }

    internal void RecordCheck(DateTime checkedAt)
    {
        LastCheckedAt = checkedAt;
    }

    internal void EarnXp(int xp)
    {
        EarnedXp = xp;
    }
}
