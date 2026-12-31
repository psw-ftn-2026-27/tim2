export interface WalletBalanceDto {
  balance: number;
}

export interface TransactionDto {
  id: string;
  amount: number;
  createdAt: string;
  isCancelled: boolean;
  name: string | null;
  isRefund: boolean;
}

export interface UserWalletDto {
  userId: string;
  email: string;
  balance: number;
}

export interface DepositDto {
  amount: number;
}

export interface UserTransactionDto {
  id: string;
  amount: number;
  createdAt: string;
  adminId: string | null;
  isCancelled: boolean;
  name: string | null;
}

export interface TourOfferDto {
  tourId: string;
  name: string;
  price: number;
  discountPercent: number | null;
  discountedPrice: number | null;
}

export interface CartItemDto {
  tourId: string;
  name: string;
  price: number;
  discountPercent: number | null;
  discountedPrice: number | null;
}

export interface CartDto {
  items: CartItemDto[];
  totalPrice: number;
}

export interface PurchasedTourDto {
  tourId: string;
  name: string;
  price: number;
  paidPrice: number;
  purchasedAt: string;
  refundDeadline: string;
  refundedAt: string | null;
  isReducedPrice: boolean;
  isStarted: boolean;
  couponCode: string | null;
  couponDiscount: number | null;
}

export interface PurchaseGiftCardDto {
  recipientEmail: string;
  amount: number;
  message: string | null;
}

export type GiftCardStatus = 'Valid' | 'Used' | 'Expired';

export interface GiftCardDto {
  id: string;
  amount: number;
  message: string;
  otherPartyEmail: string;
  expiresAt: string;
  status: GiftCardStatus;
}

export interface GiftCardOverviewDto {
  received: GiftCardDto[];
  sent: GiftCardDto[];
}

export interface CreateCouponDto {
  productId: string | null;
  percent: number;
  expiresOn: string;
}

export interface CouponDto {
  id: string;
  code: string;
  percent: number;
  expiresOn: string;
  productId: string | null;
  productName: string | null;
}

export interface CouponProductDto {
  id: string;
  name: string;
}

export interface CreateDiscountDto {
  productIds: string[];
  percent: number;
  startsOn: string;
  endsOn: string;
}

export interface UpdateDiscountDto {
  productIds: string[];
  percent: number;
  startsOn: string;
  endsOn: string;
}

export interface DiscountProductDto {
  productId: string;
  name: string;
}

export type DiscountStatus = 'Scheduled' | 'Active' | 'Ended';

export interface DiscountDto {
  id: string;
  percent: number;
  startsOn: string;
  endsOn: string;
  endedOn: string | null;
  status: DiscountStatus;
  products: DiscountProductDto[];
  lastDay: string;
  sales: DiscountSalesDto | null;
}

export interface UsableGiftCardDto {
  id: string;
  amount: number;
  expiresAt: string;
}

export interface CartWithGiftCardDto {
  totalPrice: number;
  discount: number;
  newTotalPrice: number;
  forfeitedAmount: number;
}

export interface CartWithCouponDto {
  tourId: string;
  tourName: string;
  discount: number;
  newTotalPrice: number;
}

export interface PurchaseCartDto {
  giftCardId: string | null;
  couponCode: string | null;
}

export interface DiscountSalesDto {
  during: number;
  before: number;
}

export interface DiscountedTourDto {
  tourId: string;
  name: string;
  price: number;
  discountPercent: number;
  discountedPrice: number;
}

export interface SalesAnalyticsDto {
  earnings: number;
  salesCount: number;
  refundsCount: number;
  refundedPercent: number;
  averagePaidPrice: number;
  days: DailySalesDto[];
  topTours: TourSalesDto[];
  priceRanges: PriceRangeSalesDto[];
  durations: DurationSalesDto[];
}

export interface DailySalesDto {
  day: string;
  earnings: number;
  salesCount: number;
  refundsCount: number;
}

export interface TourSalesDto {
  tourId: string;
  name: string;
  salesCount: number;
  keptCount: number;
  earnings: number;
}

export interface PriceRangeDto {
  from: number;
  to: number;
}

export interface PriceRangeSalesDto {
  from: number;
  to: number;
  keptCount: number;
  earnings: number;
}

export interface DurationSalesDto {
  minMinutes: number;
  maxMinutes: number | null;
  keptCount: number;
  earnings: number;
}

export interface PriceAlertDto {
  id: string;
  productId: string;
  productName: string;
  targetPrice: number;
  currentPrice: number | null;
  difference: number | null;
  triggeredAt: string | null;
}

export interface CreatePriceAlertDto {
  productId: string;
  targetPrice: number;
}

export interface UpdatePriceAlertDto {
  targetPrice: number;
}

export interface PriceHistoryDto {
  targetPrice: number;
  days: DailyPriceDto[];
  discountedPeriods: DiscountedDaysDto[];
}

export interface DailyPriceDto {
  day: string;
  price: number;
}

export interface DiscountedDaysDto {
  from: string;
  to: string;
  percent: number;
}

export interface AddToursToCartDto {
  tourIds: string[];
}

export interface CreateBudgetPlanDto {
  name: string;
  amount: number;
  startsOn: string;
  endsOn: string;
}

export interface UpdateBudgetPlanDto {
  name: string;
  amount: number;
  startsOn: string;
  endsOn: string;
}

export interface BudgetPlanDto {
  id: string;
  name: string;
  amount: number;
  startsOn: string;
  endsOn: string;
  spent: number;
  remaining: number;
  usage: 'WithinBudget' | 'NearLimit' | 'Exceeded';
}

export interface BudgetPurchaseDto {
  tourId: string;
  name: string;
  price: number;
  purchasedAt: string;
}

export interface BudgetPlanDetailsDto {
  plan: BudgetPlanDto;
  purchases: BudgetPurchaseDto[];
  analysis: BudgetAnalysisDto;
}

export interface BudgetAnalysisDto {
  purchaseCount: number;
  largestPurchase: number;
  elapsedDays: number;
  daysLeft: number;
  averagePerDay: number;
  projectedSpent: number;
  projectedUsage: 'WithinBudget' | 'NearLimit' | 'Exceeded';
  dailyLimit: number | null;
  nearLimitReachedOn: string | null;
  exceededOn: string | null;
  days: DailySpendingDto[];
}

export interface DailySpendingDto {
  day: string;
  spent: number;
  spentByEndOfDay: number;
}

export interface RecommendedTourDto {
  tourId: string;
  name: string;
  price: number;
  purchaseCount: number;
  matchesPreferences: boolean;
}

export interface BudgetRecommendationsDto {
  tours: RecommendedTourDto[];
  combination: RecommendedTourDto[];
  combinationTotal: number;
}
