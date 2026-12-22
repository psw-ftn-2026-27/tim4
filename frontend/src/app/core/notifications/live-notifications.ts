import { Injectable, effect, inject, signal } from '@angular/core';
import type { HubConnection } from '@microsoft/signalr';
import { Auth } from '../auth/auth';

// How long to wait before each new attempt to connect: at once, then ever longer, and from
// then on every 30 seconds, for as long as the user is signed in.
const RETRY_DELAYS_MS = [0, 2_000, 10_000, 30_000];

function retryDelay(previousAttempts: number): number {
  return RETRY_DELAYS_MS[previousAttempts] ?? 30_000;
}

// The live connection to the server's notifications hub (SignalR). It lives as long as the app
// shell: it opens when a user is signed in and closes at once on logout; a guest has none.
// The SignalR package is loaded only when the first connection opens, so a guest never
// downloads it and it stays out of the app's initial bundle.
// The server's message carries no data, it only says "a new one arrived". So the connection never
// changes the view: each message, and each reconnect after a dropped connection, changes
// `changed`, and the bell and the first page of the notifications list then read again from the
// server. A connection that fails shows nothing and keeps trying.
@Injectable({ providedIn: 'root' })
export class LiveNotifications {
  private readonly auth = inject(Auth);
  private readonly version = signal(0);
  readonly changed = this.version.asReadonly();

  private connection: HubConnection | null = null;
  // Grows on every sign-in and sign-out, so work started for an earlier user stops.
  private session = 0;

  constructor() {
    // An effect, because the signed-in user (a signal) drives something outside the component
    // tree: the connection is closed and, with a token, opened again whenever the token changes.
    effect(() => {
      const token = this.auth.accessToken();
      this.session++;
      void this.connection?.stop();
      this.connection = null;
      if (token !== null) {
        void this.open(this.session);
      }
    });
  }

  private async open(session: number): Promise<void> {
    const { HubConnectionBuilder, LogLevel } = await import('@microsoft/signalr');
    if (session !== this.session) return;

    const connection = new HubConnectionBuilder()
      // A browser cannot set a header on a WebSocket, so the token goes in the query string.
      .withUrl('/api/notifications/hub', {
        accessTokenFactory: () => this.auth.accessToken() ?? '',
      })
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: (context) => retryDelay(context.previousRetryCount),
      })
      .configureLogging(LogLevel.None)
      .build();
    connection.on('NewNotification', () => this.notify());
    // What arrived while the connection was down is read again after it comes back.
    connection.onreconnected(() => this.notify());
    this.connection = connection;
    await this.start(connection, session);
  }

  // Automatic reconnect covers only a connection that was once open, so the first start is
  // repeated here until it succeeds or the user signs out. A start that succeeds only after a
  // failed one is announced like a reconnect, because the bell and the list could not be read
  // while the server was down.
  private async start(connection: HubConnection, session: number): Promise<void> {
    for (let attempt = 0; session === this.session; attempt++) {
      try {
        await connection.start();
        if (attempt > 0) this.notify();
        return;
      } catch {
        await new Promise((resolve) => setTimeout(resolve, retryDelay(attempt + 1)));
      }
    }
  }

  private notify(): void {
    this.version.update((version) => version + 1);
  }
}
