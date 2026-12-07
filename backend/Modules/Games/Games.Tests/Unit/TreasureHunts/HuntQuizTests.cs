using FluentAssertions;
using Games.Domain.Questions;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHunts;

public class HuntQuizTests
{
    [Fact]
    public void Treasure_hunt_quiz_without_a_location_and_range_cannot_be_created()
    {
        var questions = new QuizQuestions([new Question("Čiji spomenik stoji na trgu?", [new AnswerOption("Miletića", true), new AnswerOption("Zmaja", false)])]);

        var creation = () => new HuntQuiz("Trg slobode", "Odgovorite na pitanja.", questions, null!);

        creation.Should().Throw<DomainException>();
    }
}
