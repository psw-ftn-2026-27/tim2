using Exploration.Domain.Tours;

namespace Exploration.Application.TourLocationSearchAnalytics;

public sealed record DifficultyCountDto(TourDifficulty Difficulty, int SearchCount);
