using Exploration.Domain.Surveys;

namespace Exploration.Application.SurveyManagement;

public sealed record SurveyDto(
    Guid Id,
    string Name,
    string Description,
    SurveyStatus Status);
