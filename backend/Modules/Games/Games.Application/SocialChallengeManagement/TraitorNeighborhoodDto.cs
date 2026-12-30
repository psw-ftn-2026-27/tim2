namespace Games.Application.SocialChallengeManagement;

public sealed record TraitorNeighborhoodDto(int RadiusInMeters, int RequiredQuizCount, List<TraitorNeighborhoodQuizDto> Quizzes);
