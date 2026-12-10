import { Injectable, effect, inject, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { Auth } from '../auth/auth';

// The live connection to the server's notifications hub (SignalR). It lives as long as the app
// shell: it opens when a user is signed in and closes at once on logout; a guest has none.
// The server's message carries no data, it only says "a new one arrived". So the connection never
// changes the view: each message, and each reconnect after a dropped connection, changes
// `changed`, and the bell and the first page of the notifications list read it in their
// httpResource to read again from the server, the way they read BarRefresh.
// A connection that fails shows nothing; the bell is right again after the next navigation.
@Injectable({ providedIn: 'root' })
export class LiveNotifications {
  private readonly auth = inject(Auth);
  private readonly version = signal(0);
  readonly changed = this.version.asReadonly();

  private connection: HubConnection | null = null;

  constructor() {
    // An effect, because the signed-in user (a signal) drives something outside the component
    // tree: the connection is closed and, with a token, opened again whenever the token changes.
    effect(() => {
      const token = this.auth.accessToken();
      void this.connection?.stop();
      this.connection = null;
      if (token !== null) {
        this.connection = this.open();
      }
    });
  }

  private open(): HubConnection {
    const connection = new HubConnectionBuilder()
      // A browser cannot set a header on a WebSocket, so the token goes in the query string.
      .withUrl('/api/notifications/hub', {
        accessTokenFactory: () => this.auth.accessToken() ?? '',
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.None)
      .build();
    connection.on('NewNotification', () => this.notify());
    // What arrived while the connection was down is read again after it comes back.
    connection.onreconnected(() => this.notify());
    void this.start(connection);
    return connection;
  }

  private async start(connection: HubConnection): Promise<void> {
    try {
      await connection.start();
    } catch {
      // No connection: the app works as before, without live updates.
    }
  }

  private notify(): void {
    this.version.update((version) => version + 1);
  }
}
