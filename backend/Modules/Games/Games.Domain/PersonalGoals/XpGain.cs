namespace Games.Domain.PersonalGoals;

// One solution that brought the player XP, whatever kind of challenge it came from.
public sealed record XpGain(XpSource Source, int Xp, DateTime EarnedAt);
