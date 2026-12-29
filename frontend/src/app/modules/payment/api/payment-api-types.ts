export type TransactionStatus = 'Available' | 'Cancelled';
export type TransactionKind = 'Credit' | 'Purchase' | 'GiftCard' | 'Refund';

export interface WalletBalanceDto {
  availableBalance: number;
}

export interface WalletTransactionDto {
  id: string;
  amount: number;
  submittedAt: string;
  administratorId: string | null;
  status: TransactionStatus;
  cancelledByAdministratorId: string | null;
  cancelledAt: string | null;
  kind: TransactionKind;
  purchaseId: string | null;
  entityId: string | null;
  giftCardId: string | null;
  purchaseItemName: string | null;
  purchaseItemId: string | null;
  refundRequestId: string | null;
  refundUnavailableReason: string | null;
}

export interface WalletTransactionSearchDto {
  status: TransactionStatus | null;
}

export interface ExplorerWalletDto {
  userId: string;
  email: string;
  balance: number;
}

export interface CreditWalletDto {
  amount: number;
}

export interface AddToCartDto {
  entityId: string;
}

export interface CartItemDto {
  id: string;
  productId: string;
  entityId: string;
  name: string;
  price: number;
  regularPrice: number;
}

export interface CartDto {
  id: string | null;
  items: CartItemDto[];
  total: number;
}

export interface CartCheckoutDto {
  id: string;
  items: CartItemDto[];
  total: number;
  availableBalance: number;
  appliedCoupon: CheckoutCouponDto | null;
  totalToPay: number;
  appliedGiftCard: CheckoutGiftCardDto | null;
  availableGiftCard: AvailableGiftCardDto | null;
}

export interface CheckoutGiftCardDto {
  giftCardId: string;
  amount: number;
  discount: number;
  isValid: boolean;
  invalidReason: string | null;
}

export interface AvailableGiftCardDto {
  giftCardId: string;
  amount: number;
  validUntil: string;
}

export interface CheckoutCouponDto {
  couponId: string;
  code: string;
  productId: string;
  discountPercent: number;
  discount: number;
  isValid: boolean;
  invalidReason: string | null;
}

export interface ApplyCouponDto {
  code: string;
}

export interface ConfirmCheckoutDto {
  totalToPay: number;
}

export interface PurchasedItemDto {
  id: string;
  productId: string;
  entityId: string;
  name: string;
  price: number;
}

export interface CompletedPurchaseDto {
  id: string;
  purchasedAt: string;
  items: PurchasedItemDto[];
  total: number;
  appliedCoupon: PurchaseCouponDto | null;
  appliedGiftCard: PurchaseGiftCardDto | null;
}

export interface PurchaseGiftCardDto {
  giftCardId: string;
  amount: number;
  discount: number;
}

export interface PurchaseCouponDto {
  code: string;
  productId: string;
  discountPercent: number;
  discount: number;
}

export interface OwnerCouponDto {
  code: string;
  discountPercent: number;
  validUntil: string;
  productName: string | null;
  isValid: boolean;
}

export interface OwnerProductDto {
  id: string;
  name: string;
}

export interface CreateCouponDto {
  discountPercent: number;
  validUntil: string;
  productId: string | null;
}

export type DiscountStatus = 'Scheduled' | 'Active' | 'Finished';

export interface OwnerDiscountDto {
  id: string;
  products: OwnerProductDto[];
  percent: number;
  firstDay: string;
  lastDay: string;
  status: DiscountStatus;
}

export interface CreateDiscountDto {
  productIds: string[];
  percent: number;
  firstDay: string;
  lastDay: string;
}

export interface ChangeDiscountDto {
  productIds: string[];
  percent: number;
  firstDay: string;
  lastDay: string;
}

export interface DiscountSuccessDto {
  discountId: string;
  products: ProductSuccessDto[];
}

export interface ProductSuccessDto {
  productId: string;
  productName: string;
  during: PeriodSalesDto;
  before: PeriodSalesDto | null;
  averageChange: number | null;
}

export interface PeriodSalesDto {
  saleCount: number;
  dayCount: number;
  averagePerDay: number;
}

export type GiftCardStatus = 'Valid' | 'Redeemed' | 'Expired';

export interface GiftCardDto {
  id: string;
  giverId: string;
  giverEmail: string | null;
  recipientId: string;
  recipientEmail: string | null;
  amount: number;
  message: string;
  createdAt: string;
  validUntil: string;
  status: GiftCardStatus;
}

export interface BuyGiftCardDto {
  recipientEmail: string;
  amount: number;
  message: string;
}

export type RefundReason =
  'ContentMismatch' | 'TourCannotBeCompleted' | 'TechnicalProblem' | 'PersonalCircumstances';
export type RefundStatus = 'Pending' | 'Approved' | 'Rejected';

export interface RefundFormDto {
  purchaseId: string;
  purchaseItemId: string;
  entityId: string;
  name: string;
  paidAmount: number;
  purchasedAt: string;
  requestDeadline: string;
  canRequest: boolean;
  unavailableReason: string | null;
  personalCircumstancesAvailable: boolean;
  personalCircumstancesUnavailableReason: string | null;
}

export interface RefundMessageDto {
  id: string;
  content: string;
  senderId: string;
  sentAt: string;
}

export interface RefundSummaryDto {
  id: string;
  purchaseId: string;
  purchaseItemId: string;
  name: string;
  paidAmount: number;
  submittedAt: string;
  reason: RefundReason;
  status: RefundStatus;
}

export interface RefundRequestDto {
  id: string;
  purchaseId: string;
  purchaseItemId: string;
  name: string;
  paidAmount: number;
  purchasedAt: string;
  submittedAt: string;
  reason: RefundReason;
  description: string;
  status: RefundStatus;
  decidedBy: string | null;
  decidedAt: string | null;
  decisionExplanation: string | null;
  responseDeadline: string;
  messages: RefundMessageDto[];
}

export interface RequestRefundDto {
  purchaseId: string;
  purchaseItemId: string;
  reason: RefundReason;
  description: string;
}

export interface SendRefundMessageDto {
  content: string;
}

export interface AdminRefundSummaryDto {
  request: RefundSummaryDto;
  buyerId: string;
  buyerEmail: string | null;
}

export interface AdminRefundRequestDto {
  request: RefundRequestDto;
  buyerId: string;
  buyerEmail: string | null;
  canDecide: boolean;
  tourStarted: boolean | null;
  approvalUnavailableReason: string | null;
}

export interface RefundClarificationDto {
  content: string;
}

export interface RefundDecisionDto {
  explanation: string;
}

export interface RefundStatisticsDto {
  total: number;
  pending: number;
  approved: number;
  rejected: number;
  returnedEc: number;
  averageProcessingHours: number | null;
}

export interface RefundRiskDto {
  buyerId: string;
  buyerEmail: string | null;
  evaluatedAt: string;
  from: string;
  score: number | null;
  reliability: string;
  paidItems: number;
  requestedItems: number;
  signals: RefundRiskSignalDto[];
  timeline: RefundRiskMonthDto[];
  description: string;
}

export interface RefundRiskSignalDto {
  name: string;
  explanation: string;
  points: number;
}

export interface RefundRiskMonthDto {
  month: string;
  paidItems: number;
  requests: number;
  approved: number;
  rejected: number;
}

export type PriceChangeReason = 'RegularPriceChanged' | 'DiscountStarted' | 'DiscountEnded';

export interface ActivePriceAlertDto {
  id: string;
  productId: string;
  targetPrice: number;
}

export interface PriceAlertFormDto {
  entityId: string;
  productName: string | null;
  currentPrice: number | null;
  existingAlert: ActivePriceAlertDto | null;
  unavailableReason: string | null;
}

export interface PriceHistoryPointDto {
  recordedAt: string;
  regularPrice: number;
  effectivePrice: number;
  discountPercent: number | null;
  reason: PriceChangeReason;
}

export interface DiscountPeriodDto {
  firstDay: string;
  lastDay: string;
}

export interface PriceAlertDto {
  id: string;
  entityId: string;
  productName: string;
  currentPrice: number;
  targetPrice: number;
  difference: number;
  history: PriceHistoryPointDto[];
  discountPeriods: DiscountPeriodDto[];
}

export interface SetPriceAlertDto {
  entityId: string;
  targetPrice: number;
}

export interface ChangeTargetPriceDto {
  targetPrice: number;
}
