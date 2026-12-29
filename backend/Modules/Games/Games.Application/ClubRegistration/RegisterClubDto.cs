namespace Games.Application.ClubRegistration;

public sealed record RegisterClubDto(Guid ConquestId, Guid ClubId, List<Guid> ParticipantIds);
