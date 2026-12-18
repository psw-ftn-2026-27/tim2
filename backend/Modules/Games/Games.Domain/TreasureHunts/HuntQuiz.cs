using Games.Domain.Questions;
using Games.Domain.QuizLocations;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHunts;

// The first challenge of a treasure hunt. It has no XP and no state of its own, because it follows its treasure hunt.
public sealed record HuntQuiz
{
    private const int MinimumNameLength = 3;
    private const int MaximumNameLength = 60;
    private const int MaximumInstructionsLength = 1000;

    public string Name { get; private init; }
    public string Instructions { get; private init; }
    public QuizQuestions Questions { get; private init; }
    public QuizLocation Location { get; private init; }

    private HuntQuiz()
    {
        Name = null!;
        Instructions = null!;
        Questions = null!;
        Location = null!;
    }

    public HuntQuiz(string name, string instructions, QuizQuestions questions, QuizLocation location)
    {
        ValidateName(name);
        ValidateInstructions(instructions);
        if (questions is null)
        {
            throw new DomainException("A treasure hunt quiz requires questions.");
        }
        if (location is null)
        {
            throw new DomainException("A treasure hunt quiz requires a location and a range, because it is where the treasure hunt starts.");
        }

        Name = name.Trim();
        Instructions = instructions.Trim();
        Questions = questions;
        Location = location;
    }

    private static void ValidateName(string name)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length < MinimumNameLength || trimmedName.Length > MaximumNameLength)
        {
            throw new DomainException($"A treasure hunt quiz name must have from {MinimumNameLength} to {MaximumNameLength} characters.");
        }
    }

    private static void ValidateInstructions(string instructions)
    {
        var trimmedInstructions = instructions?.Trim() ?? string.Empty;
        if (trimmedInstructions.Length == 0)
        {
            throw new DomainException("A treasure hunt quiz requires instructions.");
        }
        if (trimmedInstructions.Length > MaximumInstructionsLength)
        {
            throw new DomainException($"Treasure hunt quiz instructions can have at most {MaximumInstructionsLength} characters.");
        }
    }
}
