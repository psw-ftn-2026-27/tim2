using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.GiftCards;

public sealed class GiftCard : AggregateRoot
{
    public const int MinAmount = 10;
    public const int MaxAmount = 1000;
    public const int MaxMessageLength = 200;
    public const int ValidityInYears = 3;
    public const int ExpiryNoticeDays = 30;

    public Guid SenderId { get; private set; }
    public Guid RecipientId { get; private set; }
    public int Amount { get; private set; }
    public string Message { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? UsedAt { get; private set; }
    // Set once the recipient was told that the card is about to expire, so they are told only once.
    public DateTime? ExpiryNoticeSentAt { get; private set; }

    private GiftCard()
    {
        Message = null!;
    }

    public GiftCard(Guid senderId, Guid recipientId, int amount, string? message, DateTime now) : base(Guid.NewGuid())
    {
        if (senderId == recipientId)
        {
            throw new DomainException("A gift card cannot be sent to yourself.");
        }
        if (amount < MinAmount || amount > MaxAmount)
        {
            throw new DomainException($"A gift card amount must be between {MinAmount} and {MaxAmount} EC.");
        }
        if (message is not null && message.Length > MaxMessageLength)
        {
            throw new DomainException($"A gift card message can have at most {MaxMessageLength} characters.");
        }

        SenderId = senderId;
        RecipientId = recipientId;
        Amount = amount;
        Message = message ?? string.Empty;
        CreatedAt = now;
        ExpiresAt = now.AddYears(ValidityInYears);
    }

    public GiftCardStatus CurrentStatus(DateTime now)
    {
        if (UsedAt is not null)
        {
            return GiftCardStatus.Used;
        }

        return now > ExpiresAt ? GiftCardStatus.Expired : GiftCardStatus.Valid;
    }

    public void MarkExpiryNoticeSent(DateTime now)
    {
        if (ExpiryNoticeSentAt is not null)
        {
            throw new DomainException("The recipient was already told that the gift card expires soon.");
        }
        if (CurrentStatus(now) != GiftCardStatus.Valid || now < ExpiresAt.AddDays(-ExpiryNoticeDays))
        {
            throw new DomainException($"Only a valid gift card in its last {ExpiryNoticeDays} days expires soon.");
        }

        ExpiryNoticeSentAt = now;
    }

    public void Use(Guid buyerId, DateTime now)
    {
        EnsureUsableBy(buyerId, now);

        UsedAt = now;
    }

    public void EnsureUsableBy(Guid buyerId, DateTime now)
    {
        if (buyerId != RecipientId)
        {
            throw new DomainException("Only the recipient of a gift card can use it.");
        }
        if (CurrentStatus(now) == GiftCardStatus.Used)
        {
            throw new DomainException("The gift card has already been used.");
        }
        if (CurrentStatus(now) == GiftCardStatus.Expired)
        {
            throw new DomainException("The gift card has expired.");
        }
    }

    public int DiscountOn(int totalPrice)
    {
        return Math.Min(Amount, totalPrice);
    }

    public int ForfeitedOn(int totalPrice)
    {
        return Amount - DiscountOn(totalPrice);
    }
}
