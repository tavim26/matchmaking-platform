import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { CurrentUser, LoginRequest, LoginResponse } from '../models/auth.models';
import { AuthService } from './auth.service';

const TOKEN_KEY = 'token';

interface JwtPayload {
  sub: string;
  unique_name: string;
  role?: string | string[];
  exp: number;
}

function decodeToken(token: string): JwtPayload | null {
  try {
    const base64 = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    return JSON.parse(atob(base64)) as JwtPayload;
  } catch {
    return null;
  }
}

function isUsable(payload: JwtPayload | null): payload is JwtPayload {
  return payload !== null && payload.exp * 1000 > Date.now();
}

@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly authService = inject(AuthService);

  private readonly token = signal<string | null>(this.loadToken());

  private readonly payload = computed(() => {
    const token = this.token();
    return token ? decodeToken(token) : null;
  });

  readonly isLoggedIn = computed(() => this.payload() !== null);

  readonly user = computed<CurrentUser | null>(() => {
    const payload = this.payload();
    return payload ? { id: payload.sub, username: payload.unique_name } : null;
  });

  readonly roles = computed<string[]>(() => {
    const role = this.payload()?.role;
    if (role === undefined) {
      return [];
    }
    return Array.isArray(role) ? role : [role];
  });

  readonly isAdmin = computed(() => this.roles().includes('Admin'));

  readonly isModerator = computed(() => this.isAdmin() || this.roles().includes('Moderator'));

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.authService.login(request).pipe(tap((response) => this.setToken(response.token)));
  }

  logout(): void {
    localStorage.removeItem(TOKEN_KEY);
    this.token.set(null);
  }

  getToken(): string | null {
    return this.token();
  }

  private setToken(token: string): void {
    localStorage.setItem(TOKEN_KEY, token);
    this.token.set(token);
  }

  private loadToken(): string | null {
    const token = localStorage.getItem(TOKEN_KEY);
    if (token && isUsable(decodeToken(token))) {
      return token;
    }
    localStorage.removeItem(TOKEN_KEY);
    return null;
  }
}