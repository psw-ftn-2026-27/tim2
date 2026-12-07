using FluentAssertions;
using Games.Domain.Locations;
using Games.Domain.Questions;
using Games.Domain.QuizLocations;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHunts;

public class HuntQuizTests
{
    private const string ValidName = "Trg slobode";
    private const string ValidInstructions = "Odgovorite na pitanja.";

    private static QuizQuestions CreateQuestions()
    {
        return new QuizQuestions([new Question("Čiji spomenik stoji na trgu?", [new AnswerOption("Miletića", true), new AnswerOption("Zmaja", false)])]);
    }

    private static QuizLocation CreateLocation()
    {
        return new QuizLocation(new Location(45.2551, 19.8451), 50);
    }

    [Fact]
    public void Treasure_hunt_quiz_without_a_location_and_range_cannot_be_created()
    {
        var questions = CreateQuestions();

        var creation = () => new HuntQuiz(ValidName, ValidInstructions, questions, null!);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("123456789012345678901234567890123456789012345678901234567890")]
    public void Treasure_hunt_quiz_with_a_name_of_three_or_sixty_characters_is_created(string name)
    {
        var questions = CreateQuestions();
        var location = CreateLocation();

        var quiz = new HuntQuiz(name, ValidInstructions, questions, location);

        quiz.Name.Should().Be(name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("  ab  ")]
    [InlineData("1234567890123456789012345678901234567890123456789012345678901")]
    public void Treasure_hunt_quiz_with_a_name_outside_the_allowed_length_cannot_be_created(string name)
    {
        var questions = CreateQuestions();
        var location = CreateLocation();

        var creation = () => new HuntQuiz(name, ValidInstructions, questions, location);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \t\n ")]
    public void Treasure_hunt_quiz_with_empty_instructions_cannot_be_created(string instructions)
    {
        var questions = CreateQuestions();
        var location = CreateLocation();

        var creation = () => new HuntQuiz(ValidName, instructions, questions, location);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Treasure_hunt_quiz_with_instructions_of_one_thousand_characters_is_created()
    {
        var questions = CreateQuestions();
        var location = CreateLocation();
        var instructions = new string('a', 1000);

        var quiz = new HuntQuiz(ValidName, instructions, questions, location);

        quiz.Instructions.Should().Be(instructions);
    }

    [Fact]
    public void Treasure_hunt_quiz_with_instructions_longer_than_one_thousand_characters_cannot_be_created()
    {
        var questions = CreateQuestions();
        var location = CreateLocation();

        var creation = () => new HuntQuiz(ValidName, new string('a', 1001), questions, location);

        creation.Should().Throw<DomainException>();
    }
}
