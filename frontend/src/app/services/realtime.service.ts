import { Injectable, effect, inject, signal, untracked } from '@angular/core';
import { HubConnection, HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { environment } from '../../environments/environment';
import {
  MatchCancelledEvent,
  MatchCompletedEvent,
  MatchDisputedEvent,
  MatchFoundEvent,
  MatchStartedEvent,
  SanctionEvent,
} from '../models/realtime.models';
import { SessionService } from './session.service';

@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private readonly session = inject(SessionService);

  private connection: HubConnection | null = null;

  private readonly matchFoundSubject = new Subject<MatchFoundEvent>();
  private readonly matchStartedSubject = new Subject<MatchStartedEvent>();
  private readonly matchCancelledSubject = new Subject<MatchCancelledEvent>();
  private readonly matchCompletedSubject = new Subject<MatchCompletedEvent>();
  private readonly matchDisputedSubject = new Subject<MatchDisputedEvent>();
  private readonly sanctionSubject = new Subject<SanctionEvent>();

  readonly matchFound$ = this.matchFoundSubject.asObservable();
  readonly matchStarted$ = this.matchStartedSubject.asObservable();
  readonly matchCancelled$ = this.matchCancelledSubject.asObservable();
  readonly matchCompleted$ = this.matchCompletedSubject.asObservable();
  readonly matchDisputed$ = this.matchDisputedSubject.asObservable();
  readonly sanction$ = this.sanctionSubject.asObservable();

  readonly connected = signal(false);

  constructor() {
    effect(() => {
      if (this.session.isLoggedIn()) {
        untracked(() => this.connect());
      } else {
        untracked(() => this.disconnect());
      }
    });
  }

  private async connect(): Promise<void> {
    if (this.connection) {
      return;
    }

    const connection = new HubConnectionBuilder()
      .withUrl(environment.hubUrl, {
        accessTokenFactory: () => this.session.getToken() ?? '',
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on('MatchFound', (event: MatchFoundEvent) => this.matchFoundSubject.next(event));
    connection.on('MatchStarted', (event: MatchStartedEvent) =>
      this.matchStartedSubject.next(event),
    );
    connection.on('MatchCancelled', (event: MatchCancelledEvent) =>
      this.matchCancelledSubject.next(event),
    );
    connection.on('MatchCompleted', (event: MatchCompletedEvent) =>
      this.matchCompletedSubject.next(event),
    );
    connection.on('MatchDisputed', (event: MatchDisputedEvent) =>
      this.matchDisputedSubject.next(event),
    );
    connection.on('SanctionReceived', (event: SanctionEvent) => this.sanctionSubject.next(event));

    connection.onreconnecting(() => this.connected.set(false));
    connection.onreconnected(() => this.connected.set(true));
    connection.onclose(() => this.connected.set(false));

    this.connection = connection;

    try {
      await connection.start();
      this.connected.set(true);
    } catch (error) {
      console.error('Could not connect to the real-time hub', error);
      this.connection = null;
    }
  }

  private async disconnect(): Promise<void> {
    const connection = this.connection;
    this.connection = null;
    this.connected.set(false);

    if (connection) {
      await connection.stop();
    }
  }
}