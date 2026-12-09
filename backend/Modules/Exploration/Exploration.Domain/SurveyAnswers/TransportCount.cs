using Exploration.Domain.Tours;

namespace Exploration.Domain.SurveyAnswers;

public sealed record TransportCount(TransportMode Transport, int AnswerCount);
