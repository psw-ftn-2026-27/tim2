using Exploration.Application.SurveyAnswers;

namespace Exploration.Application.SurveyResults;

// MostWantedArea is null when the survey has no answers, and TourSuggestion when it has fewer than five. Each answer carries its location, so the answers are also
// the pins on the map.
public sealed record SurveyResultsDto(
    string Name,
    int AnswerCount,
    List<DifficultyVoteDto> DifficultyVotes,
    List<TagVoteDto> TagVotes,
    List<TransportCountDto> TransportCounts,
    int WithoutTransportCount,
    MostWantedAreaDto? MostWantedArea,
    List<SurveyAnswerDto> Answers,
    TourSuggestionDto? TourSuggestion);
