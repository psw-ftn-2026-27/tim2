namespace Payment.Domain.BudgetPlans;

// A purchase as a budget sees it: when it was made (UTC) and the price it cost after a discount and a coupon.
public sealed record BudgetPurchase(DateTime PurchasedAt, int Price);
