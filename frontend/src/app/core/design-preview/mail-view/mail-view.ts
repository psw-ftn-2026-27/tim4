import { Component, inject, signal } from '@angular/core';
import { FormField, email, form, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../shared/util/server-message';
import { ProbeMail } from './probe-mail';

interface MailForm {
  recipient: string;
  teamName: string;
  gatheringAt: string;
}

const EMPTY_MAIL: MailForm = { recipient: '', teamName: '', gatheringAt: '' };

// A date-and-time field holds local time without a zone ("2026-12-08T14:05"); the server gets
// the same moment in UTC, with "Z".
function toUtc(local: string): string {
  return new Date(local).toISOString();
}

// The probe page of mail (Mail): asks for a team-gathering notice through the same IMailSender
// every module uses. The team name is optional on purpose: a mail without it fails as a job,
// which then shows on /jobs.
@Component({
  imports: [FormField, RouterLink],
  selector: 'app-mail-view',
  templateUrl: './mail-view.html',
})
export class MailView {
  private readonly probeMail = inject(ProbeMail);

  protected readonly mailForm = form(signal<MailForm>({ ...EMPTY_MAIL }), (path) => {
    required(path.recipient, { message: 'Unesite mejl primaoca.' });
    email(path.recipient, { message: 'Mejl nije ispravan.' });
    required(path.gatheringAt, { message: 'Unesite vreme okupljanja.' });
  });

  protected readonly pending = signal(false);
  protected readonly notice = signal<string | null>(null);
  protected readonly sendError = signal<string | null>(null);

  protected async send(event: Event): Promise<void> {
    event.preventDefault();
    if (this.pending()) return;
    if (!this.mailForm().valid()) {
      this.mailForm().markAsTouched();
      return;
    }
    this.pending.set(true);
    this.sendError.set(null);
    this.notice.set(null);
    try {
      await this.probeMail.send({
        recipient: this.mailForm.recipient().value(),
        teamName: this.mailForm.teamName().value(),
        gatheringAt: toUtc(this.mailForm.gatheringAt().value()),
      });
      this.mailForm().reset({ ...EMPTY_MAIL });
      this.notice.set('Mejl je zatražen.');
    } catch (failure) {
      this.sendError.set(serverMessage(failure, 'Mejl nije zatražen.'));
    } finally {
      this.pending.set(false);
    }
  }
}
