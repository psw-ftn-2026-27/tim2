using Shared.Domain.Exceptions;

namespace Games.Domain.Questions;

public sealed record QuizQuestions
{
    private const int MinimumQuestionCount = 1;
    private const int MaximumQuestionCount = 15;

    private readonly List<Question> _items = [];

    public IReadOnlyList<Question> Items => _items;

    private QuizQuestions() { }

    public QuizQuestions(List<Question> questions)
    {
        var questionCount = questions?.Count ?? 0;
        if (questionCount < MinimumQuestionCount || questionCount > MaximumQuestionCount)
        {
            throw new DomainException($"A quiz must have from {MinimumQuestionCount} to {MaximumQuestionCount} questions.");
        }

        _items.AddRange(questions!);
    }
}
