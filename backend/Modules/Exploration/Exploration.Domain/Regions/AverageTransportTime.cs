using Exploration.Domain.Tours;

namespace Exploration.Domain.Regions;

// Minutes is null when no tour in the region has a time for the transport.
public sealed record AverageTransportTime(TransportMode Transport, double? Minutes);
