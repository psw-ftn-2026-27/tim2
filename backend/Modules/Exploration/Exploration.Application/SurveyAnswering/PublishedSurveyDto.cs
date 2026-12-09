namespace Exploration.Application.SurveyAnswering;

public sealed record PublishedSurveyDto(
    Guid Id,
    string Name,
    string Description,
    bool IsAnswered);
