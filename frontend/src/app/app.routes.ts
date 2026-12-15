import { Routes } from '@angular/router';
import { adminGuard, authGuard, guestGuard, moderatorGuard, playerGuard } from './guards/auth.guard';
import { Admin } from './pages/admin/admin';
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
  { path: 'reports', component: Reports, canActivate: [authGuard, playerGuard] },
  { path: 'moderation', component: Moderation, canActivate: [moderatorGuard] },
  { path: 'admin', component: Admin, canActivate: [adminGuard] },
  { path: 'play', component: Play, canActivate: [authGuard, playerGuard] },
  { path: 'login', component: Login, canActivate: [guestGuard] },
  { path: 'register', component: Register, canActivate: [guestGuard] },
  { path: 'players/:username', component: Profile },
  { path: '**', redirectTo: '' },
];