namespace Exploration.Contracts;

// How long a tour takes, in minutes: its shortest transport time, or null when it has none yet.
public sealed record TourDuration(Guid TourId, int? Minutes);
