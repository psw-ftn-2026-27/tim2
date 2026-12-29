using Identity.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.FollowRequests;
using Social.Domain.FollowRequests;

namespace Social.Application.FollowRequestSending;

public sealed class FollowRequestSendingService
{
    private readonly IFollowRequestRepository _followRequestRepository;
    private readonly FollowRequestService _followRequestService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIdentityApi _identityApi;

    public FollowRequestSendingService(
        IFollowRequestRepository followRequestRepository,
        FollowRequestService followRequestService,
        IUnitOfWork unitOfWork,
        IIdentityApi identityApi)
    {
        _followRequestRepository = followRequestRepository;
        _followRequestService = followRequestService;
        _unitOfWork = unitOfWork;
        _identityApi = identityApi;
    }

    public async Task SendAsync(Guid senderId, SendFollowRequestDto dto)
    {
        var receiver = await _identityApi.GetExplorerAsync(dto.ReceiverId);
        if (receiver is null)
        {
            throw new NotFoundException($"User {dto.ReceiverId} does not exist.");
        }

        var requestsBetweenUsers = await _followRequestRepository.GetBetweenUsersAsync(senderId, dto.ReceiverId);

        var request = _followRequestService.Send(senderId, dto.ReceiverId, requestsBetweenUsers, DateTime.UtcNow);

        _followRequestRepository.Add(request);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task WithdrawAsync(Guid requestId, Guid userId)
    {
        var request = await _followRequestRepository.GetByIdAsync(requestId);
        if (request is null)
        {
            throw new NotFoundException($"Follow request {requestId} does not exist.");
        }

        request.Withdraw(userId);
        _followRequestRepository.Remove(request);
        await _unitOfWork.SaveChangesAsync();
    }
}
