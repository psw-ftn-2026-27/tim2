namespace Exploration.Contracts;

// How long a tour takes, in minutes: its shortest transport time.
public sealed record TourDuration(Guid TourId, int Minutes);
