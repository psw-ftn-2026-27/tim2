using Exploration.Domain.Tours;

namespace Exploration.Application.SurveyResults;

public sealed record DifficultyVoteDto(TourDifficulty Difficulty, int VoteCount);
