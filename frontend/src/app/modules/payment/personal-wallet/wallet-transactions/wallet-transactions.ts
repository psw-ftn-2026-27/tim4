import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatDate, formatDateTime } from '../../../../shared/util/format';
import { TransactionKind, WalletTransactionDto } from '../../api/payment-api-types';

// The server refuses to reverse a payment older than this; the button is hidden then, and the
// server still decides for a payment that turns 24 hours old while the page is open.
const REVERSIBLE_FOR_MS = 24 * 60 * 60 * 1000;

const KINDS: Record<TransactionKind, { label: string; mark: string }> = {
  Credit: { label: 'Uplata od administratora', mark: '+' },
  Refund: { label: 'Povracaj EC', mark: '+' },
  Purchase: { label: 'Kupovina', mark: '−' },
  GiftCard: { label: 'Poklon kartica', mark: '🎁' },
};

// The server's message for a reversal it refused, shown in the row of that payment.
export interface ReverseError {
  transactionId: string;
  message: string;
}

// The wallet's changes by day, like a bank statement: what it was, when, and how much.
// The administrator's page also gets "Storniraj" on each payment that is not reversed yet;
// the page owns the question, the command and its error, this list only shows them.
@Component({
  imports: [RouterLink],
  selector: 'app-wallet-transactions',
  styleUrl: './wallet-transactions.scss',
  templateUrl: './wallet-transactions.html',
})
export class WalletTransactions {
  // Newest first, as the server sends them.
  readonly transactions = input.required<WalletTransactionDto[]>();
  readonly allowRefund = input(false);
  readonly allowReverse = input(false);
  // The payment whose reversal waits for confirmation in its row.
  readonly confirmingId = input<string | null>(null);
  readonly pending = input(false);
  readonly reverseError = input<ReverseError | null>(null);

  readonly reverseAsked = output<string>();
  readonly reverseConfirmed = output<string>();
  readonly reverseCancelled = output<void>();

  protected readonly kinds = KINDS;

  // Only a payment from the last 24 hours that is not reversed yet; the balance is the server's rule.
  protected canReverse(transaction: WalletTransactionDto): boolean {
    const age = Date.now() - new Date(transaction.submittedAt).getTime();
    return (
      this.allowReverse() &&
      transaction.kind === 'Credit' &&
      transaction.status !== 'Cancelled' &&
      age < REVERSIBLE_FOR_MS
    );
  }

  protected reverseErrorOf(transaction: WalletTransactionDto): string | null {
    const error = this.reverseError();
    return error?.transactionId === transaction.id ? error.message : null;
  }

  protected isInflow(kind: TransactionKind): boolean {
    return kind === 'Credit' || kind === 'Refund';
  }

  // The transactions under their date.
  protected readonly days = computed(() => {
    const days: { date: string; items: WalletTransactionDto[] }[] = [];
    for (const transaction of this.transactions()) {
      const date = formatDate(transaction.submittedAt);
      const last = days[days.length - 1];
      if (last?.date === date) {
        last.items.push(transaction);
      } else {
        days.push({ date, items: [transaction] });
      }
    }
    return days;
  });

  // Only the time: the date is the heading of the day.
  protected time(value: string): string {
    return formatDateTime(value).split(' ')[1];
  }
}
