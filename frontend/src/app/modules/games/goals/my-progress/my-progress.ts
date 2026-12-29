import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { form, min, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { repeatEvery } from '../../../../shared/position/repeat-every';
import {
  formatDateTime,
  formatMinutes,
  formatNumber,
  formatProgress,
} from '../../../../shared/util/format';
import { challengeMessage } from '../../location-challenges/location-challenge-authoring';
import {
  BadgeDto,
  GoalStatisticsDto,
  PersonalGoalDto,
  PlayerTitle,
  TitleProgressDto,
  XpAwardDto,
  XpSource,
} from '../../api/games-api-types';
import { BadgeCard } from '../badge-card/badge-card';
import { GoalForm, GoalFormValue, GOAL_LABELS } from '../goal-form/goal-form';
import { Goals } from '../goals';

const PAGE_SIZE = 20;
const MAX_ACTIVE = 5;
const MINUTE = 60_000;
const MINUTES_PER_DAY = 24 * 60;

const TITLES: Record<PlayerTitle, string> = {
  Beginner: 'Početnik',
  Explorer: 'Istraživač',
  Adventurer: 'Avanturista',
  Champion: 'Šampion',
};

const SOURCES: Record<XpSource, string> = {
  Location: 'Lokacijski izazov',
  Quiz: 'Kviz',
  Social: 'Društveni izazov',
  TreasureHunt: 'Potraga za blagom',
  Relay: 'Štafeta',
  SummitConquest: 'Osvajanje vrhova',
};

@Component({
  selector: 'app-my-progress',
  imports: [BadgeCard, GoalForm, RouterLink],
  templateUrl: './my-progress.html',
  styleUrl: './my-progress.scss',
})
export class MyProgress {
  private readonly goals = inject(Goals);
  private readonly returnPage = this.goals.takeXpPage();
  private readonly now = signal(Date.now());
  private readonly value = signal<GoalFormValue>({
    type: 'Experience',
    target: null,
    deadline: '',
  });

  protected readonly tab = signal<'active' | 'history' | 'xp' | 'badges'>(
    this.returnPage === null ? 'active' : 'xp',
  );
  protected readonly goalPage = signal(1);
  protected readonly xpPage = signal(this.returnPage ?? 1);
  protected readonly active = httpResource<PersonalGoalDto[]>(() => '/api/games/goals');
  protected readonly history = httpResource<PageResult<PersonalGoalDto>>(() =>
    this.tab() === 'history' ? '/api/games/goals/history?page=' + this.goalPage() : undefined,
  );
  protected readonly statistics = httpResource<GoalStatisticsDto[]>(() =>
    this.tab() === 'history' ? '/api/games/goals/statistics' : undefined,
  );
  protected readonly titles = httpResource<TitleProgressDto>(() =>
    this.tab() === 'xp' ? '/api/games/experience/titles' : undefined,
  );
  protected readonly xpHistory = httpResource<PageResult<XpAwardDto>>(() =>
    this.tab() === 'xp' ? '/api/games/experience/history?page=' + this.xpPage() : undefined,
  );
  // Newest first, as the server returns them.
  protected readonly badges = httpResource<BadgeDto[]>(() =>
    this.tab() === 'badges' ? '/api/games/experience/badges' : undefined,
  );

  protected readonly visibleGoals = computed(() =>
    (this.active.hasValue() ? this.active.value() : []).filter(
      (goal) => new Date(goal.deadline).getTime() > this.now(),
    ),
  );
  protected readonly canCreate = computed(
    () => this.active.hasValue() && this.visibleGoals().length < MAX_ACTIVE,
  );
  protected readonly goalPages = computed(() =>
    Math.ceil((this.history.hasValue() ? this.history.value().totalCount : 0) / PAGE_SIZE),
  );
  protected readonly averageMinutes = computed(() => {
    if (!this.statistics.hasValue()) return null;
    const rows = this.statistics.value();
    const fulfilled = rows.reduce((total, row) => total + row.fulfilled, 0);
    const minutes = rows.reduce(
      (total, row) => total + (row.averageMinutesToFulfill ?? 0) * row.fulfilled,
      0,
    );
    return fulfilled === 0 ? null : minutes / fulfilled;
  });
  protected readonly xpPages = computed(() =>
    Math.ceil((this.xpHistory.hasValue() ? this.xpHistory.value().totalCount : 0) / PAGE_SIZE),
  );

  protected readonly creating = signal(false);
  protected readonly editing = signal<PersonalGoalDto | null>(null);
  private readonly originalMinute = computed(() => {
    const goal = this.editing();
    if (!goal) return '';
    const deadline = new Date(goal.deadline);
    const local = new Date(deadline.getTime() - deadline.getTimezoneOffset() * MINUTE);
    return local.toISOString().slice(0, 16);
  });
  protected readonly deleting = signal<PersonalGoalDto | null>(null);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);
  protected readonly expirationMessage = signal<string | null>(null);
  private successUntil = 0;

  protected readonly goalForm = form(this.value, (path) => {
    required(path.target, { message: 'Unesite ciljnu vrednost.' });
    min(path.target, 1, { message: 'Unesite broj veći od nule.' });
    validate(path.target, ({ value }) => {
      const target = value();
      const minTarget = this.editing()?.progress ?? 0;
      if (target === null) return null;
      if (!Number.isInteger(target) || target > 2_147_483_647) {
        return { kind: 'integer', message: 'Unesite ceo broj do 2.147.483.647.' };
      }
      return target < minTarget
        ? { kind: 'progress', message: 'Ciljna vrednost mora biti najmanje trenutni napredak.' }
        : null;
    });
    required(path.deadline, { message: 'Unesite rok.' });
    validate(path.deadline, ({ value }) => {
      const deadline = value();
      if (!deadline) return null;
      const date = new Date(this.unchangedDeadline(deadline) ?? deadline);
      if (deadline.length !== 16 || !Number.isFinite(date.getTime()) || date.getUTCFullYear() > 9999) {
        return { kind: 'date', message: 'Unesite ispravan datum i vreme.' };
      }
      return date.getTime() <= this.now()
        ? { kind: 'future', message: 'Unesite rok u budućnosti.' }
        : null;
    });
  });

  protected readonly goalLabels = GOAL_LABELS;
  protected readonly titleLabels = TITLES;
  protected readonly sourceLabels = SOURCES;
  protected readonly dateTime = formatDateTime;
  protected readonly number = formatNumber;
  protected readonly duration = formatMinutes;
  protected readonly progress = formatProgress;

  private readonly clock = repeatEvery(1000, () => this.refreshTime());

  private refreshTime(): void {
    const previousTime = this.now();
    const currentTime = Date.now();
    this.now.set(currentTime);
    if (this.success() && currentTime >= this.successUntil) this.success.set(null);
    const selected = this.editing() ?? this.deleting();
    if (selected && new Date(selected.deadline).getTime() <= currentTime) {
      const action = this.editing() ? 'izmeniti' : 'obrisati';
      this.closeAction();
      this.expirationMessage.set('Cilj je u međuvremenu istekao i više ga nije moguće ' + action + '.');
    }
    if (
      this.active.hasValue() &&
      this.active.value().some((goal) => {
        const deadline = new Date(goal.deadline).getTime();
        return deadline > previousTime && deadline <= currentTime;
      })
    ) {
      this.reloadGoals();
    }
  }

  protected selectTab(tab: 'active' | 'history' | 'xp' | 'badges'): void {
    this.closeAction();
    this.tab.set(tab);
    this.refreshTime();
  }

  protected rememberXpPage(): void {
    this.goals.rememberXpPage(this.xpPage());
  }

  protected openCreate(): void {
    this.closeAction();
    this.goalForm().reset({ type: 'Experience', target: null, deadline: '' });
    this.creating.set(true);
  }

  protected openEdit(goal: PersonalGoalDto): void {
    this.closeAction();
    this.editing.set(goal);
    this.goalForm().reset({
      type: goal.type,
      target: goal.target,
      deadline: this.originalMinute(),
    });
  }

  private unchangedDeadline(value: string): string | null {
    const goal = this.editing();
    return goal && value === this.originalMinute() ? goal.deadline : null;
  }

  protected confirmDelete(goal: PersonalGoalDto): void {
    this.closeAction();
    this.deleting.set(goal);
  }

  protected closeAction(): void {
    this.creating.set(false);
    this.editing.set(null);
    this.deleting.set(null);
    this.error.set(null);
    this.success.set(null);
    this.expirationMessage.set(null);
  }

  protected remaining(deadline: string): string {
    const minutes = Math.max(0, Math.ceil((new Date(deadline).getTime() - this.now()) / MINUTE));
    const days = Math.floor(minutes / MINUTES_PER_DAY);
    const remainingMinutes = minutes % MINUTES_PER_DAY;
    if (days === 0) return formatMinutes(remainingMinutes);

    const dayLabel = days % 10 === 1 && days % 100 !== 11 ? 'dan' : 'dana';
    const daysText = formatNumber(days) + ' ' + dayLabel;
    return remainingMinutes === 0 ? daysText : daysText + ' i ' + formatMinutes(remainingMinutes);
  }

  protected sourceLink(award: XpAwardDto): string[] | null {
    if (!award.sourceName) return null;

    switch (award.source) {
      case 'Quiz':
        return ['/games/quizzes', award.sourceId, 'solve'];
      case 'Location':
        return ['/games/location-challenges', award.sourceId, 'play'];
      case 'Social':
        return ['/games/social-challenges', award.sourceId];
      default:
        return null;
    }
  }

  protected async save(): Promise<void> {
    if (this.pending()) return;
    this.refreshTime();
    const editing = this.editing();
    if (!editing && !this.creating()) return;
    if (this.goalForm().invalid()) {
      this.goalForm().markAsTouched();
      return;
    }
    const { type, target, deadline } = this.value();
    if (target === null) return;

    const dto = { target, deadline: this.unchangedDeadline(deadline) ?? new Date(deadline).toISOString() };
    let message = 'Cilj je dodat.';
    if (editing) {
      message = target === editing.progress
        ? 'Cilj je izmenjen i uspešno ispunjen!'
        : 'Cilj je izmenjen.';
    }
    await this.runCommand(
      () => (editing ? this.goals.update(editing.id, dto) : this.goals.create({ ...dto, type })),
      message,
      'Čuvanje cilja nije uspelo.',
    );
  }

  protected async remove(id: string): Promise<void> {
    this.refreshTime();
    if (this.deleting()?.id !== id) return;
    await this.runCommand(
      () => this.goals.delete(id),
      'Cilj je obrisan.',
      'Brisanje cilja nije uspelo.',
    );
  }

  protected reloadGoals(): void {
    this.active.reload();
    this.history.reload();
    this.statistics.reload();
  }

  private async runCommand(
    command: () => Promise<void>,
    successMessage: string,
    failureMessage: string,
  ): Promise<void> {
    if (this.pending()) return;
    this.pending.set(true);
    this.error.set(null);
    this.success.set(null);
    try {
      await command();
      this.closeAction();
      this.successUntil = Date.now() + 5000;
      this.success.set(successMessage);
      this.reloadGoals();
    } catch (failure) {
      this.error.set(challengeMessage(failure, failureMessage));
    } finally {
      this.pending.set(false);
    }
  }
}
