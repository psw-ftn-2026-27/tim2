using Exploration.Application.Tours;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourAuthoring;

public sealed record CreateTourDto(
    string Name,
    string Description,
    TourDifficulty Difficulty,
    List<string> Tags,
    RecommendedGroupSizeDto? RecommendedGroupSize = null,
    int Price = 0,
    Guid? SourceSurveyId = null,
    SourceZoneDto? SourceZone = null);
