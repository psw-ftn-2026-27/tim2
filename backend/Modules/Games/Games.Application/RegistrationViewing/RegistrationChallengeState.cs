namespace Games.Application.RegistrationViewing;

// Current is the challenge the club has to solve now. A registration that is no longer active has none, so all of its
// unsolved challenges are Upcoming.
public enum RegistrationChallengeState
{
    Solved,
    Current,
    Upcoming
}
