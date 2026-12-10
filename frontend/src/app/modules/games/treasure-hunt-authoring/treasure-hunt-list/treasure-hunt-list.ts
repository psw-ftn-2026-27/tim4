import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { TreasureHuntDto } from '../../api/games-api-types';
import { AdminTabs } from '../../quiz-authoring/admin-tabs/admin-tabs';
import { STATUS_LABELS } from '../../quiz-authoring/challenge-list/challenge-list';
import { TreasureHuntAuthoring } from '../treasure-hunt-authoring';

// The administrator's treasure hunts in one table; a draft can be deleted after a confirmation
// in its row.
@Component({
  imports: [AdminTabs, RouterLink],
  selector: 'app-treasure-hunt-list',
  styleUrl: './treasure-hunt-list.scss',
  templateUrl: './treasure-hunt-list.html',
})
export class TreasureHuntList {
  private readonly authoring = inject(TreasureHuntAuthoring);

  protected readonly hunts = httpResource<TreasureHuntDto[]>(() => '/api/games/treasure-hunts');

  protected readonly statusLabels = STATUS_LABELS;

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  // The hunt whose deletion waits for the administrator's confirmation.
  protected readonly deleting = signal<string | null>(null);

  protected askToDelete(id: string): void {
    this.error.set(null);
    this.notice.set(null);
    this.deleting.set(id);
  }

  protected cancelDelete(): void {
    this.error.set(null);
    this.deleting.set(null);
  }

  protected async remove(id: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      await this.authoring.remove(id);
      this.deleting.set(null);
      this.notice.set('Potraga je obrisana.');
      this.hunts.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Potraga nije obrisana.'));
    } finally {
      this.pending.set(false);
    }
  }
}
