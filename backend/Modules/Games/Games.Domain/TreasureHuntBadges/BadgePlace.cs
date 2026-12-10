using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHuntBadges;

// Only the place is stored; the name prefix and the image key are derived from it each time.
public sealed record BadgePlace
{
    private const int FirstPlace = 1;
    private const int LastPlace = 3;

    public int Value { get; private init; }

    private BadgePlace() { }

    public BadgePlace(int value)
    {
        if (value < FirstPlace || value > LastPlace)
        {
            throw new DomainException($"A badge place must be from {FirstPlace} to {LastPlace}.");
        }

        Value = value;
    }

    public string NamePrefix()
    {
        return Value switch
        {
            1 => "Gold Seeker",
            2 => "Silver Seeker",
            _ => "Bronze Seeker"
        };
    }

    // The three images are fixed in advance, so the key names one of them.
    public string ImageKey()
    {
        return Value switch
        {
            1 => "gold",
            2 => "silver",
            _ => "bronze"
        };
    }
}
