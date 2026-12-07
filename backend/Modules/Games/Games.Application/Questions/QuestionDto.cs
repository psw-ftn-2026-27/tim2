namespace Games.Application.Questions;

public sealed record QuestionDto(string Text, List<AnswerOptionDto> Options);
