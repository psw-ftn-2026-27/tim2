using Payment.Application.TourPurchaseTokens;

namespace Payment.Application.BudgetTracking;

// The purchases that count towards the plan, the latest first, and what the analysis derives from them.
public sealed record BudgetPlanDetailsDto(BudgetPlanDto Plan, List<BudgetPurchaseDto> Purchases, BudgetAnalysisDto Analysis);
