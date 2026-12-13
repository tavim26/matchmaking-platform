import { Routes } from '@angular/router';
import { Home } from './pages/home/home';
import { Leaderboard } from './pages/leaderboard/leaderboard';
import { Play } from './pages/play/play';
import { Login } from './pages/login/login';
import { Register } from './pages/register/register';

export const routes: Routes = [
  { path: '', component: Home },
  { path: 'leaderboard', component: Leaderboard },
  { path: 'play', component: Play },
  { path: 'login', component: Login },
  { path: 'register', component: Register },
  { path: '**', redirectTo: '' },
];