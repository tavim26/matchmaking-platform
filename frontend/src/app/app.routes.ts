import { Routes } from '@angular/router';
import { adminGuard, authGuard, guestGuard, moderatorGuard, playerGuard } from './guards/auth.guard';

export const routes: Routes = [
  { path: '', loadComponent: () => import('./pages/home/home').then((m) => m.Home) },
  {
    path: 'leaderboard',
    loadComponent: () => import('./pages/leaderboard/leaderboard').then((m) => m.Leaderboard),
  },
  {
    path: 'reports',
    canActivate: [authGuard, playerGuard],
    loadComponent: () => import('./pages/reports/reports').then((m) => m.Reports),
  },
  {
    path: 'moderation',
    canActivate: [moderatorGuard],
    loadComponent: () => import('./pages/moderation/moderation').then((m) => m.Moderation),
  },
  {
    path: 'admin',
    canActivate: [adminGuard],
    loadComponent: () => import('./pages/admin/admin').then((m) => m.Admin),
  },
  {
    path: 'play',
    canActivate: [authGuard, playerGuard],
    loadComponent: () => import('./pages/play/play').then((m) => m.Play),
  },
  {
    path: 'login',
    canActivate: [guestGuard],
    loadComponent: () => import('./pages/login/login').then((m) => m.Login),
  },
  {
    path: 'register',
    canActivate: [guestGuard],
    loadComponent: () => import('./pages/register/register').then((m) => m.Register),
  },
  {
    path: 'players/:username',
    loadComponent: () => import('./pages/profile/profile').then((m) => m.Profile),
  },
  { path: '**', redirectTo: '' },
];