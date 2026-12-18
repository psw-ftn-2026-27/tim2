using Exploration.Domain.Locations;
using Exploration.Domain.SurveyAnswers;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.SurveyAnswers;

public class SurveyAnswerTests
{
    [Fact]
    public void Changing_an_answer_keeps_the_time_it_was_first_given()
    {
        var answer = new SurveyAnswer(Guid.NewGuid(), WellKnownUsers.Explorer,
            new AnswerChoices([TourDifficulty.Easy], ["tvrđava"], new Location(45.2517, 19.8659), TransportMode.Walking));
        var answeredAt = answer.AnsweredAt;

        answer.Change(new AnswerChoices([TourDifficulty.Hard], ["dunav"], new Location(45.2397, 19.8513), null));

        answer.AnsweredAt.Should().Be(answeredAt);
    }
}
