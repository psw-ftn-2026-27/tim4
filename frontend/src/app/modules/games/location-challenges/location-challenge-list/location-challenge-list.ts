import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { LocationChallengeDto } from '../../api/games-api-types';
import { AdminTabs } from '../../quiz-authoring/admin-tabs/admin-tabs';

import { STATUS_LABELS } from '../../quiz-authoring/challenge-list/challenge-list';
import { challengeMessage, LocationChallengeAuthoring } from '../location-challenge-authoring';

@Component({
  imports: [AdminTabs, RouterLink],
  selector: 'app-location-challenge-list',
  styleUrl: './location-challenge-list.scss',
  templateUrl: './location-challenge-list.html',
})
export class LocationChallengeList {
  private readonly authoring = inject(LocationChallengeAuthoring);
  protected readonly statusLabels = STATUS_LABELS;
  protected readonly pending = signal(false);
  protected readonly notice = signal<string | null>(null);
  protected readonly error = signal<{ id: string; message: string } | null>(null);
  protected readonly confirmation = signal<{ id: string; action: 'archive' | 'delete' } | null>(
    null,
  );
  protected readonly page = signal(this.authoring.takeReturnPage());
  protected readonly pageSize = 20;
  protected readonly challenges = httpResource<PageResult<LocationChallengeDto>>(
    () => `/api/games/location-challenges?page=${this.page()}&pageSize=${this.pageSize}`,
  );
  protected readonly pageCount = computed(() =>
    Math.max(1, Math.ceil((this.challenges.value()?.totalCount ?? 0) / this.pageSize)),
  );

  protected rememberPage(): void {
    this.authoring.returnPage.set(this.page());
  }

  protected changePage(page: number): void {
    this.confirmation.set(null);
    this.error.set(null);
    this.page.set(page);
  }

  protected async runAction(
    id: string,
    action: 'publish' | 'retire' | 'archive' | 'delete' | 'return-to-draft' | 'unarchive',
  ): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.notice.set(null);

    try {
      if (action === 'delete') {
        await this.authoring.remove(id);
      } else {
        await this.authoring.changeState(id, action);
      }
      const messages = {
        publish: 'Izazov je objavljen.',
        retire: 'Izazov je povučen.',
        archive: 'Izazov je arhiviran.',
        delete: 'Izazov je obrisan.',
        'return-to-draft': 'Izazov je vraćen u nacrt.',
        unarchive: 'Izazov je vraćen u povučeno stanje.',
      };
      this.notice.set(messages[action]);
      this.confirmation.set(null);
      if (action === 'delete' && this.page() > 1 && this.challenges.value()?.items.length === 1) {
        this.page.update((page) => page - 1);
      } else {
        this.challenges.reload();
      }
    } catch (failure) {
      this.error.set({ id, message: challengeMessage(failure, 'Radnja nije uspela.') });
    } finally {
      this.pending.set(false);
    }
  }
}
