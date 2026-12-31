using Exploration.Domain.Tours;

namespace Exploration.Domain.TourPreferences;

public sealed class TourPreferenceMatcher
{
    // An empty criterion matches no tour.
    public bool Matches(TourPreference preference, Tour tour)
    {
        var criteria = preference.Criteria;

        return criteria.Difficulties.Contains(tour.Difficulty)
            && tour.TransportTimes.Any(time => criteria.TransportModes.Contains(time.Transport))
            && tour.Tags.Any(tag => criteria.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase));
    }
}
