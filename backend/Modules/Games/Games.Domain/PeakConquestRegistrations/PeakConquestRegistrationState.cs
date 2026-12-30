namespace Games.Domain.PeakConquestRegistrations;

// What is shown and never stored: whether the registration still lasts and, if not, what ended it.
public enum PeakConquestRegistrationState
{
    Active,
    Withdrawn,
    Archived,
    Completed
}
