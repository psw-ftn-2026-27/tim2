using Exploration.Domain.Tours;

namespace Exploration.Application.SurveyResults;

// TiedDifficulties is empty when one difficulty has the most votes.
public sealed record TourSuggestionDto(
    TourDifficulty Difficulty,
    List<TourDifficulty> TiedDifficulties,
    List<string> Tags,
    MostWantedAreaDto Area);
