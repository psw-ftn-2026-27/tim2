namespace Payment.Domain.SalesAnalytics;

// A group of tours by how long they last: from MinMinutes up to, but not including, MaxMinutes.
// The last group has no upper end.
public sealed record DurationGroup
{
    // Under 1 hour, 1 to 2 hours, 2 to 4 hours, 4 hours or more.
    public static readonly IReadOnlyList<DurationGroup> All =
    [
        new(0, 60),
        new(60, 120),
        new(120, 240),
        new(240, null),
    ];

    public int MinMinutes { get; }
    public int? MaxMinutes { get; }

    private DurationGroup(int minMinutes, int? maxMinutes)
    {
        MinMinutes = minMinutes;
        MaxMinutes = maxMinutes;
    }

    public static DurationGroup For(int minutes)
    {
        return All.Single(group => minutes >= group.MinMinutes && (group.MaxMinutes is null || minutes < group.MaxMinutes));
    }
}
