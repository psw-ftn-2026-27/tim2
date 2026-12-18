using Games.Domain.HiddenPoints;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHunts;

// A location challenge of a treasure hunt. It has no XP, state or round of its own, because it follows its treasure hunt.
public sealed record HuntLocationChallenge
{
    private const int MinimumNameLength = 3;
    private const int MaximumNameLength = 60;

    public string Name { get; private init; }
    public HiddenPointLayout Layout { get; private init; }

    private HuntLocationChallenge()
    {
        Name = null!;
        Layout = null!;
    }

    public HuntLocationChallenge(string name, HiddenPointLayout layout)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length < MinimumNameLength || trimmedName.Length > MaximumNameLength)
        {
            throw new DomainException($"A treasure hunt location challenge name must have from {MinimumNameLength} to {MaximumNameLength} characters.");
        }
        if (layout is null)
        {
            throw new DomainException("A treasure hunt location challenge requires a start location and hidden points.");
        }

        Name = trimmedName;
        Layout = layout;
    }
}
