using Games.Application.Questions;

namespace Games.Application.TreasureHuntSolving;

// While the player answers, CurrentQuestion holds the next question and the result fields are null.
// After the last answer of a pass, CurrentQuestion is null and the result fields are filled; an unsolved quiz can then be retried.
public sealed record HuntQuizProgressDto(
    string Name,
    string Instructions,
    int QuestionCount,
    CurrentQuestionDto? CurrentQuestion,
    int? CorrectCount,
    int? Percentage,
    bool? IsSolved);
