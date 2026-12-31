using Games.Application.TraitorGames;
using Games.Domain.TraitorGames;
using Identity.Contracts;

namespace Games.Application.TraitorGameOffering;

// The query shows the offer as stored; an ended offer is closed only by a command.
public sealed class TraitorGameOfferingQueries
{
    private readonly ITraitorGameReadRepository _gameReadRepository;
    private readonly IIdentityApi _identityApi;

    public TraitorGameOfferingQueries(ITraitorGameReadRepository gameReadRepository, IIdentityApi identityApi)
    {
        _gameReadRepository = gameReadRepository;
        _identityApi = identityApi;
    }

    // Returns nothing when the player has no offer on the challenge or declined the latest one.
    public async Task<TraitorOfferDto?> GetOfferAsync(Guid challengeId, Guid playerId)
    {
        var offer = await _gameReadRepository.GetLatestOfferAsync(challengeId, playerId);
        var asking = offer?.Players.Single(player => player.PlayerId == playerId);
        if (offer is null || asking!.Response == TraitorGameResponse.Declined)
        {
            return null;
        }

        var names = await TraitorPlayerNames.GetAsync(_identityApi, offer.Players);
        var acceptedPlayers = offer.Players
            .Where(player => player.Response == TraitorGameResponse.Accepted)
            .Select(player => names[player.PlayerId])
            .Order()
            .ToList();
        return new TraitorOfferDto(
            offer.GameId,
            offer.Status,
            asking.Response,
            offer.OfferEndsAt,
            (int)offer.GameDuration.TotalMinutes,
            (int)offer.TraitorAbsenceLimit.TotalMinutes,
            acceptedPlayers,
            Math.Max(0, TraitorGame.MinimumPlayers - acceptedPlayers.Count),
            offer.FailureReason,
            asking.HasLeft);
    }
}
