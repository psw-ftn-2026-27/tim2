using Exploration.Domain.Tours;

namespace Exploration.Application.SurveyResults;

public sealed record TransportCountDto(TransportMode Transport, int AnswerCount);
