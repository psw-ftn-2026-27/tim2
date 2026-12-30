using Exploration.Domain.Locations;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourSessions;

public sealed class TourStarting
{
    // Returns the session the tourist continues in: the active one for the same tour, or a new one.
    // Only an active session resumes or blocks the start; a completed or abandoned one is ignored.
    public TourSession Start(Guid touristId, Guid tourId, bool isPurchased, Location? position, TourSession? activeSession)
    {
        if (!isPurchased)
        {
            throw new DomainException("You can start only a tour you have purchased.");
        }
        if (position is null)
        {
            throw new DomainException("Your position is not set. Set it before you start the tour.");
        }

        if (activeSession is { Status: TourSessionStatus.Active })
        {
            if (activeSession.TourId == tourId)
            {
                return activeSession;
            }

            throw new DomainException("Another tour is active. Leave it before you start this one.");
        }

        return new TourSession(touristId, tourId, position);
    }

    // The rules that need the tourist's other sessions live here, and the rules of the session itself in
    // TourSession.Resume (P1, P4). Only the latest session of the tour resumes, so starting a new session
    // ends the chance to resume the old one (P2, P5), and only while no other session is active (P3).
    // The existing rules of starting still hold: a purchased tour and a set position.
    public void Resume(TourSession session, TourSession? latestSessionOfTour, TourSession? activeSession, bool isPurchased,
        Location? position, DateTime now)
    {
        if (!isPurchased)
        {
            throw new DomainException("You can resume only a tour you have purchased.");
        }
        if (position is null)
        {
            throw new DomainException("Your position is not set. Set it before you resume the tour.");
        }
        if (latestSessionOfTour is null || latestSessionOfTour.Id != session.Id)
        {
            throw new DomainException("Only your latest run of this tour can be resumed.");
        }
        if (activeSession is { Status: TourSessionStatus.Active })
        {
            throw new DomainException("Another tour is active. Leave it before you resume this one.");
        }

        session.Resume(position, now);
    }
}
