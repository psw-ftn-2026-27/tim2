namespace Games.Domain.PeakConquestRegistrations;

// What is stored. The state shown to the owner is PeakConquestRegistrationState: Archived is never written here,
// because archiving a conquest does not change its registrations.
public enum PeakConquestRegistrationStatus
{
    Active,
    Withdrawn,
    Completed
}
