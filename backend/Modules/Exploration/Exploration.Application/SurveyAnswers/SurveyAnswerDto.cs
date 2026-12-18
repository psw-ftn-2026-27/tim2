using Exploration.Domain.Tours;

namespace Exploration.Application.SurveyAnswers;

public sealed record SurveyAnswerDto(
    List<TourDifficulty> Difficulties,
    List<string> Tags,
    double Latitude,
    double Longitude,
    TransportMode? Transport);
