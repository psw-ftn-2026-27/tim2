using Exploration.Domain.Tours;

namespace Exploration.Domain.SurveyAnswers;

// TiedDifficulties is empty when one difficulty has the most votes; otherwise it lists every difficulty tied at the
// top, and Difficulty is the easiest of them.
public sealed record TourSuggestion(
    TourDifficulty Difficulty,
    List<TourDifficulty> TiedDifficulties,
    List<string> Tags,
    MostWantedArea Area);
