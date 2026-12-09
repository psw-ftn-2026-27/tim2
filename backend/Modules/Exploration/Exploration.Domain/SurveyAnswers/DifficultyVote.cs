using Exploration.Domain.Tours;

namespace Exploration.Domain.SurveyAnswers;

public sealed record DifficultyVote(TourDifficulty Difficulty, int VoteCount);
