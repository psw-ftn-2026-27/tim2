using Games.Application.Locations;
using Games.Application.Quizzes;
using Games.Application.SocialChallenges;
using Games.Domain.Locations;
using Games.Domain.TraitorGames;
using Shared.Domain.Exceptions;

namespace Games.Application.SocialChallengeManagement;

public sealed class SocialChallengeManagementQueries
{
    private readonly ISocialChallengeReadRepository _challengeReadRepository;
    private readonly IQuizRepository _quizRepository;
    private readonly TraitorGameOrganizer _traitorGameOrganizer;

    public SocialChallengeManagementQueries(
        ISocialChallengeReadRepository challengeReadRepository,
        IQuizRepository quizRepository,
        TraitorGameOrganizer traitorGameOrganizer)
    {
        _challengeReadRepository = challengeReadRepository;
        _quizRepository = quizRepository;
        _traitorGameOrganizer = traitorGameOrganizer;
    }

    public async Task<SocialChallengeDto> GetByIdAsync(Guid id)
    {
        var challenge = await _challengeReadRepository.GetByIdAsync(id);
        if (challenge is null)
        {
            throw new NotFoundException($"Social challenge {id} does not exist.");
        }

        return challenge;
    }

    // The quizzes a Traitor game would count around a location chosen on the challenge form, which may not be saved yet.
    // The quizzes are loaded as aggregates, like for the offer, so the rule of which quiz counts stays in the domain.
    public async Task<TraitorNeighborhoodDto> GetTraitorNeighborhoodAsync(double latitude, double longitude)
    {
        var center = new Location(latitude, longitude);
        var settings = TraitorGameSettings.Default;
        var quizzes = await _quizRepository.GetPublishedWithLocationAsync();

        var nearbyQuizzes = _traitorGameOrganizer.NearbyQuizzes(center, quizzes, settings)
            .Select(quiz => new TraitorNeighborhoodQuizDto(
                quiz.Id,
                quiz.Name,
                new LocationDto(quiz.Location!.Location.Latitude, quiz.Location.Location.Longitude)))
            .ToList();

        return new TraitorNeighborhoodDto(settings.NeighborhoodRadiusInMeters, TraitorGame.MinimumPoints, nearbyQuizzes);
    }
}
