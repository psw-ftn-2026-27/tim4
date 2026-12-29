import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PageResult } from '../../../../shared/api/page-result';
import { formatNumber } from '../../../../shared/util/format';
import { challengeMessage } from '../../location-challenges/location-challenge-authoring';
import { SocialChallengeDto } from '../../api/games-api-types';
import { AdminTabs } from '../../quiz-authoring/admin-tabs/admin-tabs';
import { STATUS_LABELS } from '../../quiz-authoring/challenge-list/challenge-list';
import { SocialChallengePreparation } from '../social-challenge-preparation';

// The administrator's social challenges: the hours of the day each is active, how many players
// it needs, its state and the one next step of its lifecycle.
@Component({
  imports: [AdminTabs, RouterLink],
  selector: 'app-social-challenge-list',
  templateUrl: './social-challenge-list.html',
  styleUrl: './social-challenge-list.scss',
})
export class SocialChallengeList {
  private readonly auth = inject(Auth);
  private readonly preparation = inject(SocialChallengePreparation);

  protected readonly isAdministrator = computed(
    () => this.auth.user()?.roles.includes('administrator') ?? false,
  );
  protected readonly page = signal(1);
  protected readonly pageSize = 20;
  protected readonly challenges = httpResource<PageResult<SocialChallengeDto>>(() =>
    this.isAdministrator()
      ? `/api/games/social-challenges?page=${this.page()}&pageSize=${this.pageSize}`
      : undefined,
  );
  protected readonly statusLabels = STATUS_LABELS;
  protected readonly formatNumber = formatNumber;
  protected readonly notice = signal(this.preparation.takeSaveNotice());
  protected readonly pageCount = computed(() =>
    Math.max(1, Math.ceil((this.challenges.value()?.totalCount ?? 0) / this.pageSize)),
  );
  protected readonly selectedId = signal<string | null>(null);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly stateErrorId = signal<string | null>(null);

  protected async changeState(challenge: SocialChallengeDto, action?: 'publish' | 'returnToDraft' | 'unarchive'): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.notice.set(null);
    this.stateErrorId.set(null);
    try {
      switch (action ?? challenge.status) {
        case 'publish':
        case 'Draft':
          await this.preparation.publish(challenge.id);
          this.notice.set(`„${challenge.name}” je objavljen.`);
          break;
        case 'returnToDraft':
          await this.preparation.returnToDraft(challenge.id);
          this.notice.set('Izazov je vraćen u nacrt.');
          break;
        case 'unarchive':
          await this.preparation.unarchive(challenge.id);
          this.notice.set('Izazov je vraćen u povučeno stanje.');
          break;
        case 'Published':
          await this.preparation.retire(challenge.id);
          this.notice.set(`„${challenge.name}” je povučen.`);
          break;
        case 'Retired':
          await this.preparation.archive(challenge.id);
          this.notice.set(`„${challenge.name}” je arhiviran.`);
          break;
      }
      this.challenges.reload();
    } catch (failure) {
      this.stateErrorId.set(challenge.id);
      this.error.set(challengeMessage(failure, 'Promena stanja izazova nije uspela.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected hours(start: string, end: string): string {
    const showSeconds = [start, end].some((time) => time.length > 5 && time.slice(6) !== '00');
    return showSeconds ? `${start}–${end}` : `${start.slice(0, 5)}–${end.slice(0, 5)}`;
  }

  protected changePage(page: number): void {
    this.cancelDelete();
    this.page.set(page);
  }

  protected requestDelete(id: string): void {
    this.notice.set(null);
    this.error.set(null);
    this.stateErrorId.set(null);
    this.selectedId.set(id);
  }

  protected cancelDelete(): void {
    this.selectedId.set(null);
    this.error.set(null);
  }

  protected async deleteChallenge(id: string): Promise<void> {
    const wasOnlyChallengeOnPage = this.challenges.value()?.items.length === 1;
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.preparation.remove(id);
      this.cancelDelete();
      this.notice.set('Izazov je obrisan.');
      if (wasOnlyChallengeOnPage && this.page() > 1) {
        this.page.update((page) => page - 1);
      } else {
        this.challenges.reload();
      }
    } catch (failure) {
      this.error.set(challengeMessage(failure, 'Brisanje izazova nije uspelo.'));
    } finally {
      this.pending.set(false);
    }
  }
}
