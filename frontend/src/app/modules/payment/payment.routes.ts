import { Routes } from '@angular/router';
import { PersonalWallet } from './personal-wallet/personal-wallet/personal-wallet';
import { WalletAdministration } from './wallet-administration/wallet-administration/wallet-administration';
import { Cart } from './cart-checkout/cart/cart';
import { Checkout } from './cart-checkout/checkout/checkout';
import { CompletedPurchase } from './cart-checkout/completed-purchase/completed-purchase';
import { MyCoupons } from './owner-coupons/my-coupons/my-coupons';
import { MyDiscounts } from './owner-discounts/my-discounts/my-discounts';
import { MyGiftCards } from './personal-gift-cards/my-gift-cards/my-gift-cards';
import { requireRole } from '../../core/auth/require-role';
import { RequestRefund } from './refund/request-refund/request-refund';
import { MyRefundRequests } from './refund/my-refund-requests/my-refund-requests';
import { RefundRequestDetail } from './refund/refund-request-detail/refund-request-detail';
import { RefundRequests } from './refund-administration/refund-requests/refund-requests';
import { AdminRefundDetail } from './refund-administration/admin-refund-detail/admin-refund-detail';
import { RefundStatistics } from './refund-analytics/refund-statistics/refund-statistics';
import { BuyerRefundRisk } from './refund-analytics/buyer-refund-risk/buyer-refund-risk';
import { MyPriceAlerts } from './price-alerts/my-price-alerts/my-price-alerts';

export const paymentRoutes: Routes = [
  { path: 'administration/refunds/statistics', component: RefundStatistics, canActivate: [requireRole('administrator')] },
  { path: 'administration/refunds/buyers/:buyerId/risk', component: BuyerRefundRisk, canActivate: [requireRole('administrator')] },
  {
    path: 'administration/refunds',
    component: RefundRequests,
    canActivate: [requireRole('administrator')],
  },
  {
    path: 'administration/refunds/:id',
    component: AdminRefundDetail,
    canActivate: [requireRole('administrator')],
  },
  {
    path: 'refunds/new/:purchaseId/:purchaseItemId',
    component: RequestRefund,
    canActivate: [requireRole('explorer')],
  },
  { path: 'refunds', component: MyRefundRequests, canActivate: [requireRole('explorer')] },
  { path: 'refunds/:id', component: RefundRequestDetail, canActivate: [requireRole('explorer')] },
  { path: 'cart', component: Cart, canActivate: [requireRole('explorer')] },
  { path: 'checkout/:checkoutId', component: Checkout, canActivate: [requireRole('explorer')] },
  {
    path: 'purchases/:purchaseId',
    component: CompletedPurchase,
    canActivate: [requireRole('explorer')],
  },
  {
    path: 'administration',
    component: WalletAdministration,
    canActivate: [requireRole('administrator')],
  },
  { path: 'coupons', component: MyCoupons, canActivate: [requireRole('explorer')] },
  { path: 'discounts', component: MyDiscounts, canActivate: [requireRole('explorer')] },
  { path: 'gift-cards', component: MyGiftCards, canActivate: [requireRole('explorer')] },
  { path: 'price-alerts', component: MyPriceAlerts, canActivate: [requireRole('explorer')] },
  { path: '', component: PersonalWallet, canActivate: [requireRole()] },
];
