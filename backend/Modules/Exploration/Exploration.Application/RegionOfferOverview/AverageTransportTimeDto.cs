using Exploration.Domain.Tours;

namespace Exploration.Application.RegionOfferOverview;

// Minutes is null when no tour in the region has a time for the transport.
public sealed record AverageTransportTimeDto(TransportMode Transport, double? Minutes);
