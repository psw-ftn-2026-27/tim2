using Games.Application.PeakConquestRegistrations;
using Games.Application.PeakConquests;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Identity.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;
using Social.Contracts;

namespace Games.Application.RegistrationViewing;

// Stored data is projected. The conquest and the registrations are loaded only for the values their own rules give:
// the minimum team size, the state and the progress of a registration and who still takes part in it.
public sealed class RegistrationViewingQueries
{
    private const string UnknownPlayer = "Unknown player";
    private const int MaximumIdsPerIdentityCall = 100;

    private readonly IPeakConquestRepository _conquestRepository;
    private readonly IPeakConquestReadRepository _conquestReadRepository;
    private readonly IPeakConquestRegistrationRepository _registrationRepository;
    private readonly IPeakConquestRegistrationReadRepository _registrationReadRepository;
    private readonly ISocialApi _socialApi;
    private readonly IIdentityApi _identityApi;

    public RegistrationViewingQueries(
        IPeakConquestRepository conquestRepository,
        IPeakConquestReadRepository conquestReadRepository,
        IPeakConquestRegistrationRepository registrationRepository,
        IPeakConquestRegistrationReadRepository registrationReadRepository,
        ISocialApi socialApi,
        IIdentityApi identityApi)
    {
        _conquestRepository = conquestRepository;
        _conquestReadRepository = conquestReadRepository;
        _registrationRepository = registrationRepository;
        _registrationReadRepository = registrationReadRepository;
        _socialApi = socialApi;
        _identityApi = identityApi;
    }

    // Only the clubs the user is a member of now are asked for, so the registrations of a deleted club, or of one the
    // user has left, are not shown.
    public async Task<PageResult<RegistrationSummaryDto>> GetRegistrationsAsync(Guid userId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var clubs = await _socialApi.GetClubsByMemberAsync(userId);
        var ownedClubIds = clubs.Where(club => ToRoster(club).IsOwnedBy(userId)).Select(club => club.ClubId).ToList();
        var clubNames = clubs.ToDictionary(club => club.ClubId, club => club.Name);
        var stored = await _registrationReadRepository.GetVisibleToAsync(userId, clubNames.Keys.ToList(), ownedClubIds, page, pageSize);
        var registrations = await _registrationRepository.GetByIdsAsync(stored.Items.Select(row => row.Id).ToList());
        var registrationsById = registrations.ToDictionary(registration => registration.Id);
        var items = stored.Items
            .Select(row => new RegistrationSummaryDto(
                row.Id,
                row.ConquestName,
                clubNames[row.ClubId],
                registrationsById[row.Id].StateFor(row.ConquestStatus),
                row.RegisteredAt))
            .ToList();

        return new PageResult<RegistrationSummaryDto>(items, stored.TotalCount);
    }

    public async Task<RegistrationDto> GetRegistrationAsync(Guid registrationId, Guid userId)
    {
        var stored = await _registrationReadRepository.GetByIdAsync(registrationId);
        if (stored is null)
        {
            throw new NotFoundException($"Registration {registrationId} does not exist.");
        }
        var club = await GetClubAsync(stored.ClubId);
        // A conquest with a registration cannot be deleted, so both of them exist.
        var registration = (await _registrationRepository.GetByIdAsync(registrationId))!;
        registration.EnsureVisibleTo(ToRoster(club), userId);

        var conquest = (await _conquestRepository.GetByIdAsync(stored.ConquestId))!;
        var emails = await GetEmailsAsync(registration.ParticipantIds);
        var challenges = await _conquestReadRepository.GetChallengesAsync(stored.ConquestId);
        var awardedChallengeIds = await _registrationReadRepository.GetAwardedChallengeIdsAsync(userId, stored.ConquestId);
        return ToDto(stored, club, registration, conquest, emails, challenges, awardedChallengeIds, userId);
    }

    private static RegistrationDto ToDto(
        StoredRegistrationDto stored,
        ClubSummary club,
        PeakConquestRegistration registration,
        PeakConquest conquest,
        Dictionary<Guid, string> emails,
        List<PlayerPeakChallengeDto> challenges,
        List<Guid> awardedChallengeIds,
        Guid userId)
    {
        var roster = ToRoster(club);
        var minimumTeamSize = conquest.MinimumTeamSize();
        var isActive = registration.IsActive(stored.ConquestStatus);
        var currentParticipants = registration.CurrentParticipants(roster);
        return new RegistrationDto(
            stored.Id,
            stored.ConquestId,
            stored.ConquestName,
            stored.ConquestStatus,
            club.Name,
            registration.StateFor(stored.ConquestStatus),
            stored.RegisteredAt,
            minimumTeamSize,
            isActive && currentParticipants.Count < minimumTeamSize,
            roster.IsOwnedBy(userId),
            registration.ParticipantIds.Contains(userId),
            registration.SolvedChallengeCount(),
            registration.CompletedAt,
            ToBadgeDto(stored, registration.CompletedAt),
            isActive ? ToAttemptDto(registration, roster, DateTime.UtcNow) : null,
            ToParticipantDtos(registration, currentParticipants, emails),
            ToChallengeDtos(challenges, conquest, registration, isActive, awardedChallengeIds, userId));
    }

    private static ClubBadgeDto? ToBadgeDto(StoredRegistrationDto stored, DateTime? completedAt)
    {
        return completedAt is null ? null : new ClubBadgeDto(stored.ConquestName, stored.ConquestDifficulty, completedAt.Value);
    }

    private static List<RegistrationParticipantDto> ToParticipantDtos(
        PeakConquestRegistration registration, List<Guid> currentParticipants, Dictionary<Guid, string> emails)
    {
        return registration.ParticipantIds
            .Select(participantId => new RegistrationParticipantDto(
                participantId,
                emails.GetValueOrDefault(participantId, UnknownPlayer),
                currentParticipants.Contains(participantId)))
            .OrderBy(participant => participant.Email)
            .ToList();
    }

    private static RegistrationAttemptDto? ToAttemptDto(PeakConquestRegistration registration, ClubRoster roster, DateTime now)
    {
        var attempt = registration.AttemptInProgress(now);
        return attempt is null ? null : new RegistrationAttemptDto(registration.JoinedPlayers(roster, now), attempt.EndsAt);
    }

    // The completion message is taken from the conquest only for a user who was in the solved attempt.
    private static List<RegistrationChallengeDto> ToChallengeDtos(
        List<PlayerPeakChallengeDto> challenges,
        PeakConquest conquest,
        PeakConquestRegistration registration,
        bool isActive,
        List<Guid> awardedChallengeIds,
        Guid userId)
    {
        var currentChallengeId = isActive ? registration.CurrentChallenge(conquest)?.Id : null;
        var completionMessages = conquest.Challenges.ToDictionary(challenge => challenge.Id, challenge => challenge.Content.CompletionMessage);
        return challenges
            .Select(challenge =>
            {
                var solvedAttempt = registration.SolvedAttempt(challenge.Id);
                var participation = solvedAttempt?.Participants.FirstOrDefault(participant => participant.PlayerId == userId);
                return new RegistrationChallengeDto(
                    challenge,
                    ToState(challenge.Id, solvedAttempt, currentChallengeId),
                    participation is not null,
                    participation?.EarnedXp,
                    awardedChallengeIds.Contains(challenge.Id),
                    participation is null ? null : completionMessages[challenge.Id]);
            })
            .ToList();
    }

    private static RegistrationChallengeState ToState(Guid challengeId, PeakChallengeAttempt? solvedAttempt, Guid? currentChallengeId)
    {
        if (solvedAttempt is not null)
        {
            return RegistrationChallengeState.Solved;
        }
        return challengeId == currentChallengeId ? RegistrationChallengeState.Current : RegistrationChallengeState.Upcoming;
    }

    private async Task<ClubSummary> GetClubAsync(Guid clubId)
    {
        var club = await _socialApi.GetClubAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }
        return club;
    }

    private static ClubRoster ToRoster(ClubSummary club)
    {
        return new ClubRoster(club.ClubId, club.OwnerId, club.MemberIds);
    }

    // Identity takes at most 100 IDs in one call, so a larger club takes several. It leaves out a user who is no
    // longer an explorer, so such a user has no email here.
    private async Task<Dictionary<Guid, string>> GetEmailsAsync(List<Guid> userIds)
    {
        var emails = new Dictionary<Guid, string>();
        foreach (var ids in userIds.Chunk(MaximumIdsPerIdentityCall))
        {
            foreach (var explorer in await _identityApi.GetExplorersByIdsAsync(ids))
            {
                emails[explorer.UserId] = explorer.Email;
            }
        }
        return emails;
    }
}
