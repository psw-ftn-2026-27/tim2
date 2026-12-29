namespace Games.Application.TraitorTaskSolving;

// The question of an opened task and the texts of its options, without marking the correct one.
public sealed record TraitorTaskQuestionDto(string Text, List<string> Options);
