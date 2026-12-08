using Games.Application.Questions;
using Games.Application.QuizLocations;

namespace Games.Application.TreasureHuntManagement;

public sealed record HuntQuizDto(
    string Name,
    string Instructions,
    List<QuestionDto> Questions,
    QuizLocationDto Location);
