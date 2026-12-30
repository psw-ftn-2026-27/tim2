using Exploration.Application.TourReviews;
using Exploration.Application.TourSessions;
using Exploration.Application.Tours;
using Exploration.Domain.TourReviews;
using Exploration.Domain.Tours;
using Notifications.Contracts;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourReviewing;

public sealed class TourReviewingService
{
    private readonly ITourReviewRepository _reviewRepository;
    private readonly ITourRepository _tourRepository;
    private readonly ITourSessionRepository _sessionRepository;
    private readonly TourReviewWriting _reviewWriting;
    private readonly IPaymentApi _paymentApi;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public TourReviewingService(
        ITourReviewRepository reviewRepository,
        ITourRepository tourRepository,
        ITourSessionRepository sessionRepository,
        TourReviewWriting reviewWriting,
        IPaymentApi paymentApi,
        IUnitOfWork unitOfWork,
        INotificationsApi notificationsApi)
    {
        _reviewRepository = reviewRepository;
        _tourRepository = tourRepository;
        _sessionRepository = sessionRepository;
        _reviewWriting = reviewWriting;
        _paymentApi = paymentApi;
        _unitOfWork = unitOfWork;
        _notificationsApi = notificationsApi;
    }

    public async Task WriteReviewAsync(Guid touristId, Guid tourId, TourReviewDataDto dto)
    {
        var tour = await GetTourAsync(tourId);
        var lastSession = await _sessionRepository.GetLatestByTouristAndTourAsync(touristId, tourId);
        var existingReview = await _reviewRepository.GetByTouristAndTourAsync(touristId, tourId);
        var isPurchased = await _paymentApi.HasPurchasedAsync(touristId, tourId);

        var review = _reviewWriting.Write(tour, isPurchased, lastSession, existingReview, ToContent(dto), DateTime.UtcNow);

        _reviewRepository.Add(review);
        await _unitOfWork.SaveChangesAsync();

        await _notificationsApi.SendAsync(
            tour.AuthorId,
            NotificationType.TourReview,
            "New tour review",
            $"Your tour {tour.Name} was rated {review.Rating} out of 5.",
            LinkForAuthor(tour));
    }

    public async Task EditReviewAsync(Guid touristId, Guid tourId, TourReviewDataDto dto)
    {
        var review = await _reviewRepository.GetByTouristAndTourAsync(touristId, tourId);
        if (review is null)
        {
            throw new NotFoundException($"You have no review of tour {tourId}.");
        }
        var tour = await GetTourAsync(tourId);
        var lastSession = await _sessionRepository.GetLatestByTouristAndTourAsync(touristId, tourId);
        var isPurchased = await _paymentApi.HasPurchasedAsync(touristId, tourId);

        _reviewWriting.Edit(review, tour, isPurchased, lastSession, ToContent(dto), DateTime.UtcNow);

        await _unitOfWork.SaveChangesAsync();

        await _notificationsApi.SendAsync(
            tour.AuthorId,
            NotificationType.TourReview,
            "Tour review changed",
            $"A review of your tour {tour.Name} was changed. The rating is now {review.Rating} out of 5.",
            LinkForAuthor(tour));
    }

    private async Task<Tour> GetTourAsync(Guid tourId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }

        return tour;
    }

    // The author cannot open the page of an archived tour, so its link leads to the list of their tours.
    private static string LinkForAuthor(Tour tour)
    {
        return tour.Status == TourStatus.Archived ? "/exploration/mine" : $"/exploration/tours/{tour.Id}";
    }

    private static ReviewContent ToContent(TourReviewDataDto dto)
    {
        return new ReviewContent(dto.Rating, dto.Comment, dto.ImageUrls.Select(url => new ReviewImage(url)).ToList());
    }
}
