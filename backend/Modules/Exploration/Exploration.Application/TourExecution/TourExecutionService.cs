using Exploration.Application.TourSessions;
using Exploration.Application.Tours;
using Exploration.Domain.Locations;
using Exploration.Domain.TourSessions;
using Payment.Contracts;
using Positions.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourExecution;

public sealed class TourExecutionService
{
    private readonly ITourSessionRepository _sessionRepository;
    private readonly ITourRepository _tourRepository;
    private readonly TourStarting _tourStarting;
    private readonly KeyPointArrival _keyPointArrival;
    private readonly IPaymentApi _paymentApi;
    private readonly IPositionsApi _positionsApi;
    private readonly IUnitOfWork _unitOfWork;

    public TourExecutionService(
        ITourSessionRepository sessionRepository,
        ITourRepository tourRepository,
        TourStarting tourStarting,
        KeyPointArrival keyPointArrival,
        IPaymentApi paymentApi,
        IPositionsApi positionsApi,
        IUnitOfWork unitOfWork)
    {
        _sessionRepository = sessionRepository;
        _tourRepository = tourRepository;
        _tourStarting = tourStarting;
        _keyPointArrival = keyPointArrival;
        _paymentApi = paymentApi;
        _positionsApi = positionsApi;
        _unitOfWork = unitOfWork;
    }

    public async Task StartAsync(Guid touristId, Guid tourId)
    {
        var isPurchased = await _paymentApi.HasPurchasedAsync(touristId, tourId);
        var position = await _positionsApi.GetPositionAsync(touristId);
        var location = position is null ? null : new Location(position.Latitude, position.Longitude);
        var activeSession = await _sessionRepository.GetActiveByTouristAsync(touristId);

        var session = _tourStarting.Start(touristId, tourId, isPurchased, location, activeSession);

        // A resumed session is already stored, so only a new one is added.
        if (session != activeSession)
        {
            _sessionRepository.Add(session);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    // The rules live in TourStarting.Resume; the service only loads the chosen session, the latest session
    // of its tour and the active session, which the rules compare.
    public async Task ResumeAsync(Guid touristId, Guid sessionId)
    {
        var session = await _sessionRepository.GetOfTouristAsync(touristId, sessionId);
        if (session is null)
        {
            throw new NotFoundException($"Tour session {sessionId} does not exist.");
        }
        var latestSessionOfTour = await _sessionRepository.GetLatestByTouristAndTourAsync(touristId, session.TourId);
        var activeSession = await _sessionRepository.GetActiveByTouristAsync(touristId);
        var isPurchased = await _paymentApi.HasPurchasedAsync(touristId, session.TourId);
        var position = await _positionsApi.GetPositionAsync(touristId);
        var location = position is null ? null : new Location(position.Latitude, position.Longitude);

        _tourStarting.Resume(session, latestSessionOfTour, activeSession, isPurchased, location, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AbandonAsync(Guid touristId, Guid tourId)
    {
        var session = await _sessionRepository.GetActiveByTouristAndTourAsync(touristId, tourId);
        if (session is null)
        {
            throw new NotFoundException($"Tour {tourId} is not active for you.");
        }

        session.Abandon(DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CheckArrivalAsync(Guid touristId, Guid tourId)
    {
        var session = await _sessionRepository.GetActiveByTouristAndTourAsync(touristId, tourId);
        if (session is null)
        {
            throw new NotFoundException($"Tour {tourId} is not active for you.");
        }
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        var position = await _positionsApi.GetPositionAsync(touristId);
        var location = position is null ? null : new Location(position.Latitude, position.Longitude);

        _keyPointArrival.Check(session, tour, location, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }
}
