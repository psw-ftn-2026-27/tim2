using Exploration.Contracts;
using Payment.Application.Discounts;
using Payment.Domain.Discounts;
using Shared.Domain.Exceptions;

namespace Payment.Application.DiscountManagement;

public sealed class DiscountManagementService
{
    private readonly IDiscountRepository _discountRepository;
    private readonly DiscountScheduling _discountScheduling;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IExplorationApi _explorationApi;

    public DiscountManagementService(
        IDiscountRepository discountRepository,
        DiscountScheduling discountScheduling,
        IUnitOfWork unitOfWork,
        IExplorationApi explorationApi)
    {
        _discountRepository = discountRepository;
        _discountScheduling = discountScheduling;
        _unitOfWork = unitOfWork;
        _explorationApi = explorationApi;
    }

    // Known limitation: the no-overlap rule is checked against the discounts loaded here, so two
    // requests of one owner sent at the same moment can both pass it. There is no lock or
    // database constraint for it yet; an owner edits their own discounts, so the window is small.
    public async Task<Guid> CreateDiscountAsync(Guid ownerId, CreateDiscountDto dto)
    {
        var products = await GetProductsAsync(dto.ProductIds);
        var period = new DiscountPeriod(dto.StartsOn, dto.EndsOn, DiscountCalendar.Today());
        var discount = new Discount(ownerId, products, dto.Percent, period);
        var ownersDiscounts = await _discountRepository.GetByOwnerAsync(ownerId);
        _discountScheduling.EnsureNoOverlap(discount, ownersDiscounts);

        _discountRepository.Add(discount);
        await _unitOfWork.SaveChangesAsync();

        return discount.Id;
    }

    public async Task UpdateDiscountAsync(Guid ownerId, Guid discountId, UpdateDiscountDto dto)
    {
        var discount = await GetOwnDiscountAsync(ownerId, discountId);
        var products = await GetProductsAsync(dto.ProductIds);
        var today = DiscountCalendar.Today();
        discount.Update(products, dto.Percent, new DiscountPeriod(dto.StartsOn, dto.EndsOn, today), today);
        var ownersDiscounts = await _discountRepository.GetByOwnerAsync(ownerId);
        _discountScheduling.EnsureNoOverlap(discount, ownersDiscounts);

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteDiscountAsync(Guid ownerId, Guid discountId)
    {
        var discount = await GetOwnDiscountAsync(ownerId, discountId);
        discount.EnsureDeletable(DiscountCalendar.Today());

        _discountRepository.Remove(discount);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task EndDiscountEarlyAsync(Guid ownerId, Guid discountId)
    {
        var discount = await GetOwnDiscountAsync(ownerId, discountId);
        discount.EndEarly(DiscountCalendar.Today());

        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Discount> GetOwnDiscountAsync(Guid ownerId, Guid discountId)
    {
        var discount = await _discountRepository.GetByIdAsync(discountId);
        if (discount is null || discount.OwnerId != ownerId)
        {
            throw new NotFoundException($"Discount {discountId} does not exist.");
        }

        return discount;
    }

    // Every product must be a published tour; its author is the owner the discount checks against.
    private async Task<List<DiscountedProduct>> GetProductsAsync(List<Guid> productIds)
    {
        var products = new List<DiscountedProduct>();
        foreach (var productId in productIds)
        {
            var tour = await _explorationApi.GetPublishedTourAsync(productId);
            if (tour is null)
            {
                throw new NotFoundException($"Published tour {productId} does not exist.");
            }
            products.Add(new DiscountedProduct(tour.TourId, tour.AuthorId));
        }

        return products;
    }
}
