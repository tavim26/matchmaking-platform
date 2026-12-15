import { Routes } from '@angular/router';
import { authGuard, guestGuard, moderatorGuard } from './guards/auth.guard';
import { Home } from './pages/home/home';
import { Leaderboard } from './pages/leaderboard/leaderboard';
import { Play } from './pages/play/play';
import { Login } from './pages/login/login';
import { Register } from './pages/register/register';
import { Profile } from './pages/profile/profile';
import { Reports } from './pages/reports/reports';
import { Moderation } from './pages/moderation/moderation';

export const routes: Routes = [
  { path: '', component: Home },
  { path: 'leaderboard', component: Leaderboard },
  { path: 'reports', component: Reports, canActivate: [authGuard] },
  { path: 'moderation', component: Moderation, canActivate: [moderatorGuard] },
  { path: 'play', component: Play, canActivate: [authGuard] },
  { path: 'login', component: Login, canActivate: [guestGuard] },
  { path: 'register', component: Register, canActivate: [guestGuard] },
  { path: 'players/:username', component: Profile },
  { path: '**', redirectTo: '' },
];