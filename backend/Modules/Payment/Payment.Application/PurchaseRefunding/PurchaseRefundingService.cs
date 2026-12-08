using Exploration.Contracts;
using Payment.Application.TourPurchaseTokens;
using Payment.Application.Wallets;
using Payment.Domain.TourPurchaseTokens;
using Shared.Domain.Exceptions;

namespace Payment.Application.PurchaseRefunding;

public sealed class PurchaseRefundingService
{
    private readonly ITourPurchaseTokenRepository _tokenRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly PurchaseRefund _purchaseRefund;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IExplorationApi _explorationApi;

    public PurchaseRefundingService(
        ITourPurchaseTokenRepository tokenRepository,
        IWalletRepository walletRepository,
        PurchaseRefund purchaseRefund,
        IUnitOfWork unitOfWork,
        IExplorationApi explorationApi)
    {
        _tokenRepository = tokenRepository;
        _walletRepository = walletRepository;
        _purchaseRefund = purchaseRefund;
        _unitOfWork = unitOfWork;
        _explorationApi = explorationApi;
    }

    public async Task RefundAsync(Guid buyerId, Guid tourId)
    {
        var token = await _tokenRepository.GetUnrefundedAsync(buyerId, tourId);
        if (token is null)
        {
            throw new NotFoundException($"Buyer {buyerId} has no purchase of tour {tourId} to refund.");
        }

        var wallet = await _walletRepository.GetByUserIdAsync(buyerId);
        if (wallet is null)
        {
            throw new NotFoundException($"Wallet of buyer {buyerId} does not exist.");
        }

        var startedTourIds = await _explorationApi.GetStartedTourIdsAsync(buyerId, [tourId]);
        _purchaseRefund.Refund(token, wallet, startedTourIds.Contains(tourId), DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }
}
