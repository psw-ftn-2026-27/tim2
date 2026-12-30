using Games.Domain.Locations;
using Games.Domain.TimeWindows;
using Shared.Domain.Exceptions;

namespace Games.Domain.SocialChallengeContents;

// What a social challenge asks of its participants, with its limits, whether it stands alone or belongs to a peak conquest.
public sealed record SocialChallengeContent
{
    private const int MinimumNameLength = 3;
    private const int MaximumNameLength = 60;
    private const int MinimumRequiredParticipants = 2;
    private const int MaximumRequiredParticipants = 100;
    private const int MinimumRangeInMeters = 10;
    private const int MaximumRangeInMeters = 1000;
    private const int MinimumXp = 1;
    private const int MaximumXp = 1000;
    private const int MinimumCompletionMessageLength = 1;
    private const int MaximumCompletionMessageLength = 200;

    public string Name { get; private init; }
    public TimeWindow Window { get; private init; }
    public int RequiredParticipants { get; private init; }
    public int RangeInMeters { get; private init; }
    public int Xp { get; private init; }
    public string CompletionMessage { get; private init; }
    // Null while the challenge has no location yet.
    public Location? Location { get; private init; }

    private SocialChallengeContent()
    {
        Name = null!;
        Window = null!;
        CompletionMessage = null!;
    }

    public SocialChallengeContent(
        string name,
        TimeOnly start,
        TimeSpan duration,
        int requiredParticipants,
        int rangeInMeters,
        int xp,
        string completionMessage,
        Location? location)
    {
        var window = new TimeWindow(start, duration);
        Validate(name, requiredParticipants, rangeInMeters, xp, completionMessage);

        Name = name.Trim();
        Window = window;
        RequiredParticipants = requiredParticipants;
        RangeInMeters = rangeInMeters;
        Xp = xp;
        CompletionMessage = completionMessage.Trim();
        Location = location;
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

    private static void Validate(string name, int requiredParticipants, int rangeInMeters, int xp, string completionMessage)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length < MinimumNameLength || trimmedName.Length > MaximumNameLength)
        {
            throw new DomainException($"A social challenge name must have from {MinimumNameLength} to {MaximumNameLength} characters.");
        }
        if (requiredParticipants < MinimumRequiredParticipants || requiredParticipants > MaximumRequiredParticipants)
        {
            throw new DomainException($"A social challenge requires from {MinimumRequiredParticipants} to {MaximumRequiredParticipants} participants.");
        }
        if (rangeInMeters < MinimumRangeInMeters || rangeInMeters > MaximumRangeInMeters)
        {
            throw new DomainException($"A social challenge range must be from {MinimumRangeInMeters} to {MaximumRangeInMeters} meters.");
        }
        if (xp < MinimumXp || xp > MaximumXp)
        {
            throw new DomainException($"A social challenge must carry from {MinimumXp} to {MaximumXp} XP.");
        }
        var trimmedCompletionMessage = completionMessage?.Trim() ?? string.Empty;
        if (trimmedCompletionMessage.Length < MinimumCompletionMessageLength || trimmedCompletionMessage.Length > MaximumCompletionMessageLength)
        {
            throw new DomainException($"A social challenge completion message must have from {MinimumCompletionMessageLength} to {MaximumCompletionMessageLength} characters.");
        }
    }
}
