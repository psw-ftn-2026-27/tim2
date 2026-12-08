using Payment.Domain.ShoppingCarts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Wallets;

public sealed class Wallet : AggregateRoot
{
    public Guid UserId { get; private set; }
    private readonly List<Transaction> _transactions = [];
    public IReadOnlyList<Transaction> Transactions => _transactions;

    private Wallet() { }

    public Wallet(Guid userId) : base(Guid.NewGuid())
    {
        UserId = userId;
    }

    public int Balance()
    {
        return _transactions
            .Where(transaction => !transaction.IsCancelled)
            .Sum(transaction => transaction.Amount);
    }

    public void Deposit(Guid adminId, int amount)
    {
        if (amount <= 0)
        {
            throw new DomainException("Deposit amount must be a positive whole number.");
        }

        _transactions.Add(new Transaction(adminId, amount));
    }

    public void CancelDeposit(Guid transactionId, Guid adminId, DateTime now)
    {
        var transaction = _transactions.FirstOrDefault(transaction => transaction.Id == transactionId);
        if (transaction is null)
        {
            throw new NotFoundException($"Transaction {transactionId} does not exist.");
        }

        if (!transaction.IsCancelled && Balance() - transaction.Amount < 0)
        {
            throw new DomainException("Cancelling the deposit would make the wallet balance negative.");
        }

        transaction.Cancel(adminId, now);
    }

    public void Purchase(IReadOnlyList<OrderItem> items)
    {
        PurchaseItems(items, 0);
    }

    public void Purchase(IReadOnlyList<OrderItem> items, Guid giftCardId, int discount)
    {
        if (discount <= 0 || discount > items.Sum(item => item.Price))
        {
            throw new DomainException("A gift card discount must be above 0 and at most the total price.");
        }

        PurchaseItems(items, discount);
        _transactions.Add(new Transaction(giftCardId, "Gift card", discount));
    }

    private void PurchaseItems(IReadOnlyList<OrderItem> items, int discount)
    {
        if (Balance() < items.Sum(item => item.Price) - discount)
        {
            throw new DomainException("There is not enough EC in the wallet for this purchase.");
        }

        foreach (var item in items)
        {
            _transactions.Add(new Transaction(item.EntityId, item.Name, -item.Price));
        }
    }

    public void PayGiftCard(Guid giftCardId, int amount)
    {
        if (Balance() < amount)
        {
            throw new DomainException("There is not enough EC in the wallet for this gift card.");
        }

        _transactions.Add(new Transaction(giftCardId, "Gift card", -amount));
    }

    // The price paid for a returned tour comes back as one transaction marked as a refund.
    public void Refund(Guid tourId, string name, int amount)
    {
        if (amount < 0)
        {
            throw new DomainException("A refund cannot take EC from the wallet.");
        }

        _transactions.Add(Transaction.Refund(tourId, name, amount));
    }
}
